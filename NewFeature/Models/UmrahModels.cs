using System;
using System.ComponentModel.DataAnnotations;

namespace NewFeature.Models
{
    // One pilgrim as the Umrah portal (منصة العمرة) exports them (Rawahel's "Umrah: Pilgrims"
    // package): agent, group, nationality, entry and exit, programme length and the pilgrim's
    // current status. The export is a snapshot of each group's pilgrims, so an upload replaces the
    // groups it contains (a pilgrim number can repeat inside a group in the portal's own data).
    public class UmrahPilgrim
    {
        public int Id { get; set; }

        [StringLength(20)] public string? AgentNumber { get; set; }
        [StringLength(120)] public string? AgentName { get; set; }
        [StringLength(20)] public string? SubAgentCode { get; set; }
        [StringLength(120)] public string? SubAgentName { get; set; }
        [StringLength(60)] public string? AgentCountry { get; set; }

        [Required, StringLength(20)] public string GroupNumber { get; set; } = string.Empty;
        [StringLength(120)] public string? GroupName { get; set; }
        [Required, StringLength(20)] public string PilgrimNumber { get; set; } = string.Empty;

        [StringLength(60)] public string? Nationality { get; set; }
        // "ذكر" / "أنثي" as the portal spells them.
        [StringLength(10)] public string? Gender { get; set; }

        public DateTime? EntryDate { get; set; }
        // "بري" here marks a land arrival.
        [StringLength(20)] public string? ArrivalFlight { get; set; }
        [StringLength(80)] public string? EntryPort { get; set; }
        public DateTime? ExitDate { get; set; }
        [StringLength(20)] public string? DepartureFlight { get; set; }
        [StringLength(80)] public string? ExitPort { get; set; }

        public int? StayDays { get; set; }
        public int? ProgrammeDays { get; set; }
        public int? RemainingStayDays { get; set; }
        public DateTime? VisaIssueDate { get; set; }
        [StringLength(30)] public string? VisaType { get; set; }

        // "خرج من المملكة", "متواجد داخل المملكة اقل من 90 يوم", "لم يتم اصدار التأشيره" ...
        [StringLength(80)] public string? Status { get; set; }
        public bool Exited { get; set; }
        public bool IndividualB2C { get; set; }
        public bool InKingdom { get; set; }
        [StringLength(80)] public string? PresencePeriod { get; set; }
        public bool VisaExtended { get; set; }
        public bool UmrahPermitIssued { get; set; }
        public bool RawdahPermitAdded { get; set; }
    }

    // One paid voucher (فاتورة) from the Umrah portal (Rawahel's "Umrah: Vouchers" package): the
    // group it covers, its pilgrims and the amount broken down by service. Voucher numbers are
    // unique, so an upload replaces the vouchers it contains.
    public class UmrahVoucher
    {
        public int Id { get; set; }

        [Required, StringLength(20)] public string VoucherNumber { get; set; } = string.Empty;
        [StringLength(120)] public string? AgentName { get; set; }
        [StringLength(20)] public string? AgentNumber { get; set; }
        [StringLength(120)] public string? SubAgentName { get; set; }
        [StringLength(20)] public string? SubAgentCode { get; set; }
        [StringLength(20)] public string? GroupNumber { get; set; }
        [StringLength(120)] public string? GroupName { get; set; }

        public int Pilgrims { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        [StringLength(30)] public string? Status { get; set; }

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
}
