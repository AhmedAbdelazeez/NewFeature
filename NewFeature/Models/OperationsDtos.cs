using System;
using System.Collections.Generic;

namespace NewFeature.Models
{
    // One dispatch line, as the Operations page's index table and add/edit form exchange it.
    public class OperationsDispatchRecordDto
    {
        public int Id { get; set; }
        public string Direction { get; set; } = string.Empty;
        public string? DirectionName { get; set; }
        public string RentOrder { get; set; } = string.Empty;
        public string? CustomerAccount { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? BusType { get; set; }
        public string BusNumber { get; set; } = string.Empty;
        public DateTime DeliveryDate { get; set; }
        public DateTime? PlannedStart { get; set; }
        public DateTime? PlannedEnd { get; set; }
        public string? DriverNumber { get; set; }
        public string DriverName { get; set; } = string.Empty;
        public string? AdditionalDriverNumber { get; set; }
        public string? AdditionalDriverName { get; set; }
        public string? Location { get; set; }
        public string? FromLocation { get; set; }
        public string? ToLocation { get; set; }
        public double? ActualKm { get; set; }
        public double? PlannedKm { get; set; }
        public double? DieselLiters { get; set; }
        public decimal? Amount { get; set; }
        public string Completion { get; set; } = string.Empty;
    }

    // How many trips one route (grouped by its name, as Rawahel's KPI workbook does) represents.
    public class OperationsDirectionUsageDto
    {
        public string Direction { get; set; } = string.Empty;
        public string? DirectionName { get; set; }
        public int OrdersCount { get; set; }
        public double SharePercentage { get; set; }
    }

    // A labelled count: one slice of the trip-status split or of the top-customers list.
    public class OperationsCountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public double SharePercentage { get; set; }
    }

    // One calendar month of trips.
    public class OperationsMonthDto
    {
        public DateTime Month { get; set; }
        public int Trips { get; set; }
        public int Completed { get; set; }
        public double DieselLiters { get; set; }
        public double PlannedKm { get; set; }
    }

    // The eighteen indicators of Rawahel's "Operations: trips" KPI workbook, computed the way its
    // Dashboard sheet computes them, plus the four detail tables behind its charts.
    public class OperationsKpisDto
    {
        public bool HasData { get; set; }
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public int CurrentYear { get; set; }

        // Row 1
        public int TotalDispatchOrders { get; set; }          // TRIPS
        public int CompletedOrdersCount { get; set; }
        public double CompletionRatePercent { get; set; }      // COMPLETION RATE
        public int CancelledCount { get; set; }
        public double CancellationRatePercent { get; set; }    // CANCELLATION RATE
        public int StartedNotClosedCount { get; set; }         // STARTED, NOT CLOSED
        public double TripsPerDay { get; set; }                // TRIPS PER DAY (calendar days in the period)
        public double? TripsGrowthPercent { get; set; }        // TRIPS <year> VS JAN-<month> <year-1>

        // Row 2
        public int TripsPreviousYear { get; set; }             // TRIPS <year-1>
        public int TripsPreviousYearSamePeriod { get; set; }
        public int TripsCurrentYear { get; set; }              // TRIPS <year> TO <latest date>
        public double TotalDieselLiters { get; set; }          // DIESEL (LITRES)
        public double TotalPlannedKm { get; set; }             // PLANNED KM
        public double DieselPer100PlannedKm { get; set; }      // DIESEL PER 100 PLANNED KM
        public double DieselPerTrip { get; set; }              // DIESEL PER TRIP (L)

        // Row 3
        public int ClientsServedCount { get; set; }            // CUSTOMERS SERVED (distinct customer account)
        public int BusesDeployedCount { get; set; }            // BUSES USED (distinct bus number)
        public int DriversAssignedCount { get; set; }          // DRIVERS (distinct driver no. incl. second driver)
        public int RoutesCount { get; set; }                   // ROUTES (distinct direction code)
        public int TwoDriverTripsCount { get; set; }           // TWO-DRIVER TRIPS
        public decimal TripAmountCurrentYear { get; set; }     // TRIP AMOUNT <year> (SAR)

        // Details
        public List<OperationsCountItemDto> StatusBreakdown { get; set; } = new();
        public List<OperationsCountItemDto> TopCustomers { get; set; } = new();
        public List<OperationsMonthDto> Monthly { get; set; } = new();
        public List<OperationsDirectionUsageDto> TopDirections { get; set; } = new();
    }
}
