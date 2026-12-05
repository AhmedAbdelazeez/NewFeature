using System;
using System.Collections.Generic;

namespace NewFeature.Models
{
    public class MaintenanceWorkOrderDto
    {
        public int Id { get; set; }
        public string? WorkOrderNumber { get; set; }
        public int VehicleId { get; set; }
        public string VehiclePlate { get; set; } = string.Empty;
        public string? BusNumber { get; set; }
        public DateTime Date { get; set; }
        public int Odometer { get; set; }
        public string BreakdownDescription { get; set; } = string.Empty;
        public DateTime TimeIn { get; set; }
        public DateTime? TimeOut { get; set; }
        public string BranchLocation { get; set; } = string.Empty;
        public string? BreakdownLocation { get; set; }
        public string SupervisorName { get; set; } = string.Empty;
        public string TechnicianName { get; set; } = string.Empty;
        public string? TechnicianName2 { get; set; }
        public string? TechnicianName3 { get; set; }
        public string? TechnicianName4 { get; set; }
        public WorkOrderStatus Status { get; set; }
        public string Remarks { get; set; } = string.Empty;
        public List<SparePartConsumptionDto> ConsumedParts { get; set; } = new List<SparePartConsumptionDto>();
    }

    public class SparePartConsumptionDto
    {
        public int Id { get; set; }
        public int MaintenanceWorkOrderId { get; set; }
        public string PartName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public int? InventoryItemId { get; set; }
    }

    // Eight indicators, every one of them answerable from the approved "Internal work orders"
    // sheet alone (work-order number, bus, odometer, fault, in/out date and hour, up to four
    // technicians, status, supervisor, notes). Spare-parts cost and breakdown-location share were
    // dropped: the approved sheet carries neither a parts column nor a location column, so both
    // could only ever have reported figures no uploaded file actually supports.
    public class MaintenanceKpisDto
    {
        public int TotalWorkOrders { get; set; }
        public int CompletedWorkOrders { get; set; }
        public double CompletionRatePercent { get; set; }
        public double MeanTimeToRepairHours { get; set; } // MTTR, from date+hour in to date+hour out
        public int WaitingPartsCount { get; set; }        // "متوقف علي قطع غيار"
        public int InProgressCount { get; set; }          // "جاري العمل"
        public double MaintenanceBacklogRate { get; set; } // % of work orders not yet closed
        public int VehiclesServicedCount { get; set; }    // distinct buses that entered the workshop
        public int ActiveTechniciansCount { get; set; }   // distinct technicians named across all four slots

        // Not shown on the Maintenance department's own cards, because the approved work-orders
        // sheet carries neither a whole-fleet view nor a parts column. They stay on this DTO
        // because the Fleet department's cards legitimately need them, and they are computed from
        // the Vehicles and SparePartConsumptions tables those other modules maintain.
        public double FleetAvailabilityRate { get; set; }
        public decimal TotalSparePartsCost { get; set; }

        public List<BusBreakdownFrequencyDto> TopFrequentBreakdowns { get; set; } = new List<BusBreakdownFrequencyDto>();
    }

    public class BusBreakdownFrequencyDto
    {
        public string VehiclePlate { get; set; } = string.Empty;
        public string? BusNumber { get; set; }
        public int BreakdownCount { get; set; }
    }
}

namespace NewFeature.Models
{
    // One AX parts line as the Maintenance page lists and edits it. Spend is the workbook's
    // "Cost (SAR)": the AX cost value with its sign flipped.
    public class MaintenancePartLineDto
    {
        public int Id { get; set; }
        public string ObjectCode { get; set; } = string.Empty;
        public string? ObjectName { get; set; }
        public string? ObjectType { get; set; }
        public string WorkOrder { get; set; } = string.Empty;
        public System.DateTime Date { get; set; }
        public decimal? ActualKm { get; set; }
        public string? Category { get; set; }
        public string? FaultType { get; set; }
        public string? ItemNumber { get; set; }
        public string? ItemName { get; set; }
        public string? ItemName2 { get; set; }
        public decimal Quantity { get; set; }
        public string? ProductionPool { get; set; }
        public string? JournalType { get; set; }
        public string? ItemGroup { get; set; }
        public decimal? CostValue { get; set; }
        public string? UserId { get; set; }
        public decimal? Spend { get; set; }
    }

    // Rawahel's "Maintenance: parts and materials" workbook: eighteen indicators in three rows of
    // six, plus the detail tables behind its charts.
    public class MaintenancePartsKpisDto
    {
        public bool HasData { get; set; }
        public System.DateTime? FirstDate { get; set; }
        public System.DateTime? LastDate { get; set; }

        // Row 1: spend and work orders
        public decimal TotalSpend { get; set; }
        public int WorkOrders { get; set; }
        public decimal SpendPerWorkOrder { get; set; }
        public int PreviousYear { get; set; }
        public decimal SpendPreviousYear { get; set; }
        public int CurrentYear { get; set; }
        public decimal SpendCurrentYear { get; set; }
        public int ComparedThroughMonth { get; set; }
        public double? ChangeVsSamePeriodPercent { get; set; }

        // Row 2: spend by maintenance category
        public double EmergencySharePercent { get; set; }
        public double PeriodicSharePercent { get; set; }
        public decimal AccidentRepairs { get; set; }
        public decimal Tyres { get; set; }
        public decimal Batteries { get; set; }
        public decimal Renewal { get; set; }

        // Row 3: buses and lines
        public int BusesServiced { get; set; }
        public decimal SpendPerBus { get; set; }
        public int ItemLines { get; set; }
        public decimal ReturnedToWarehouse { get; set; }
        public int LinesWithoutCost { get; set; }
        public int DistinctItems { get; set; }

        public List<MaintenanceSpendItemDto> Categories { get; set; } = new();
        public List<MaintenanceSpendItemDto> VehicleSystems { get; set; } = new();
        public List<MaintenanceSpendItemDto> ItemGroups { get; set; } = new();
        public List<MaintenanceMonthDto> Months { get; set; } = new();
        public List<MaintenanceBusSpendDto> TopBuses { get; set; } = new();
    }

    public class MaintenanceSpendItemDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal Spend { get; set; }
        public double SharePercent { get; set; }
    }

    public class MaintenanceMonthDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal Spend { get; set; }
        public int WorkOrders { get; set; }
        public int Lines { get; set; }
    }

    public class MaintenanceBusSpendDto
    {
        public string Bus { get; set; } = string.Empty;
        public string? BusType { get; set; }
        public decimal Spend { get; set; }
        public int WorkOrders { get; set; }
    }
}
