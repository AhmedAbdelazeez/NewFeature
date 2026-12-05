using System;
using System.Collections.Generic;

namespace NewFeature.Models
{
    public class UmrahPilgrimDto
    {
        public int Id { get; set; }
        public string? AgentNumber { get; set; }
        public string? AgentName { get; set; }
        public string? SubAgentCode { get; set; }
        public string? SubAgentName { get; set; }
        public string? AgentCountry { get; set; }
        public string GroupNumber { get; set; } = string.Empty;
        public string? GroupName { get; set; }
        public string PilgrimNumber { get; set; } = string.Empty;
        public string? Nationality { get; set; }
        public string? Gender { get; set; }
        public DateTime? EntryDate { get; set; }
        public string? ArrivalFlight { get; set; }
        public string? EntryPort { get; set; }
        public DateTime? ExitDate { get; set; }
        public string? DepartureFlight { get; set; }
        public string? ExitPort { get; set; }
        public int? StayDays { get; set; }
        public int? ProgrammeDays { get; set; }
        public int? RemainingStayDays { get; set; }
        public DateTime? VisaIssueDate { get; set; }
        public string? VisaType { get; set; }
        public string? Status { get; set; }
        public bool Exited { get; set; }
        public bool IndividualB2C { get; set; }
        public bool InKingdom { get; set; }
        public string? PresencePeriod { get; set; }
        public bool VisaExtended { get; set; }
        public bool UmrahPermitIssued { get; set; }
        public bool RawdahPermitAdded { get; set; }
    }

    public class UmrahVoucherDto
    {
        public int Id { get; set; }
        public string VoucherNumber { get; set; } = string.Empty;
        public string? AgentName { get; set; }
        public string? AgentNumber { get; set; }
        public string? SubAgentName { get; set; }
        public string? SubAgentCode { get; set; }
        public string? GroupNumber { get; set; }
        public string? GroupName { get; set; }
        public int Pilgrims { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string? Status { get; set; }
        public decimal GroundServices { get; set; }
        public decimal EServices { get; set; }
        public decimal VisaFees { get; set; }
        public decimal Insurance { get; set; }
        public decimal Enrichment { get; set; }
        public decimal Additional { get; set; }
        public decimal Transport { get; set; }
        public decimal Hotels { get; set; }
        public decimal MakkahHotels { get; set; }
        public decimal MadinahHotels { get; set; }
        public int? ProgrammeDays { get; set; }
        public decimal ReturnedToUmrahCompany { get; set; }
        public decimal TotalAmount { get; set; }
    }

    // Both Umrah workbooks ("Umrah: Pilgrims" and "Umrah: Vouchers"), eighteen indicators each plus
    // the detail tables behind their charts.
    public class UmrahKpisDto
    {
        public UmrahPilgrimKpisDto Pilgrims { get; set; } = new();
        public UmrahVoucherKpisDto Vouchers { get; set; } = new();
    }

    public class UmrahPilgrimKpisDto
    {
        public bool HasData { get; set; }
        public DateTime? FirstEntry { get; set; }
        public DateTime? LastEntry { get; set; }

        // Row 1
        public int Pilgrims { get; set; }
        public int Entered { get; set; }
        public int Exited { get; set; }
        public int InKingdomNow { get; set; }
        public double ArrivalRatePercent { get; set; }
        public double AverageStayDays { get; set; }

        // Row 2
        public int VisaNotIssued { get; set; }
        public int VisaRejected { get; set; }
        public int AbsentReported { get; set; }
        public int ExceededProgramme { get; set; }
        public double FemaleSharePercent { get; set; }
        public int Nationalities { get; set; }

        // Row 3
        public int Agents { get; set; }
        public int Groups { get; set; }
        public double AverageGroupSize { get; set; }
        public double AverageProgrammeDays { get; set; }
        public int LandArrivals { get; set; }
        public int Deaths { get; set; }

        public List<UmrahCountItemDto> Statuses { get; set; } = new();
        public List<UmrahCountItemDto> Genders { get; set; } = new();
        public List<UmrahCountItemDto> TopNationalities { get; set; } = new();
        public List<UmrahPilgrimMonthDto> Months { get; set; } = new();
    }

    public class UmrahVoucherKpisDto
    {
        public bool HasData { get; set; }
        public DateTime? FirstIssue { get; set; }
        public DateTime? LastIssue { get; set; }

        // Row 1
        public decimal TotalAmount { get; set; }
        public int Vouchers { get; set; }
        public int Pilgrims { get; set; }
        public decimal AmountPerPilgrim { get; set; }
        public double AverageGroupSize { get; set; }
        public double AverageProgrammeDays { get; set; }

        // Row 2
        public decimal VisaFees { get; set; }
        public decimal Hotels { get; set; }
        public decimal Transport { get; set; }
        public decimal ReturnedToUmrahCompany { get; set; }
        public double ReturnMarginPercent { get; set; }
        public int Agents { get; set; }

        // Row 3
        public decimal Insurance { get; set; }
        public decimal EServices { get; set; }
        public decimal GroundServices { get; set; }
        public decimal MakkahHotels { get; set; }
        public decimal MadinahHotels { get; set; }
        public int SubAgents { get; set; }

        public List<UmrahAmountItemDto> Components { get; set; } = new();
        public List<UmrahAmountItemDto> TopAgents { get; set; } = new();
        public List<UmrahVoucherMonthDto> Months { get; set; } = new();
    }

    public class UmrahCountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public double SharePercent { get; set; }
    }

    public class UmrahAmountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public double SharePercent { get; set; }
    }

    public class UmrahPilgrimMonthDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int Entries { get; set; }
        public int Exits { get; set; }
    }

    public class UmrahVoucherMonthDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal Amount { get; set; }
        public int Pilgrims { get; set; }
        public int Vouchers { get; set; }
    }
}
