using System;
using System.ComponentModel.DataAnnotations;

namespace NewFeature.Models
{
    // One line of AX's project item journal for workshop work orders, exactly as Rawahel exports it
    // ("Maintenance: parts and materials"): one item issued to (or returned from) one work order on
    // one vehicle or other object. Every Maintenance KPI is a sum, count or distinct count over
    // these lines.
    //
    // AX books an issue as a negative quantity with a negative cost value, so the workbook's
    // "Cost (SAR)" - the spend - is the cost value with its sign flipped, and a line with a zero or
    // positive quantity is a return to the warehouse. The same work order spans many lines and the
    // same item can appear on it twice, so the rows have no natural unique key: an upload replaces
    // the whole period it covers instead.
    public class MaintenancePartLine
    {
        public int Id { get; set; }

        // AX object: a bus's company serial ("0915"), a generator, a workshop van...
        [Required, StringLength(30)]
        public string ObjectCode { get; set; } = string.Empty;

        [StringLength(60)]
        public string? ObjectName { get; set; }

        [StringLength(60)]
        public string? ObjectType { get; set; }

        [Required, StringLength(30)]
        public string WorkOrder { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public decimal? ActualKm { get; set; }

        // "طارئة-Sp", "دورية-SP", "كفرات -SP", ... (emergency, periodic, tyres ...)
        [StringLength(60)]
        public string? Category { get; set; }

        [StringLength(60)]
        public string? FaultType { get; set; }

        [StringLength(60)]
        public string? ItemNumber { get; set; }

        [StringLength(250)]
        public string? ItemName { get; set; }

        [StringLength(250)]
        public string? ItemName2 { get; set; }

        public decimal Quantity { get; set; }

        // "Production pool" in AX: the vehicle system the part belongs to (ENGINE, WHEELS...).
        [StringLength(40)]
        public string? ProductionPool { get; set; }

        [StringLength(30)]
        public string? JournalType { get; set; }

        [StringLength(40)]
        public string? ItemGroup { get; set; }

        // AX "Cost Value" as exported (negative for an issue). Blank in AX stays null: the workbook
        // counts those as "lines without cost".
        public decimal? CostValue { get; set; }

        [StringLength(30)]
        public string? UserId { get; set; }

        // The workbook's "New work order" column: 1 on the line where a work order starts, in the
        // file's own order. Work-order counts are the sum of this flag, exactly as in the workbook.
        public bool StartsWorkOrder { get; set; }
    }
}
