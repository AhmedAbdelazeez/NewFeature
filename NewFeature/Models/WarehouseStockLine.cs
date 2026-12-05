using System;
using System.ComponentModel.DataAnnotations;

namespace NewFeature.Models
{
    // One line of AX's month-end inventory value report, exactly as Rawahel exports it: one item in
    // one warehouse at one month end (the "Audit Date"). Every Warehouse KPI is a sum, count or
    // distinct count over the lines of the latest month end, or a month-by-month total.
    //
    // The same item and warehouse appear once per month end, and AX also exports lines with no
    // warehouse at all, so the rows have no natural unique key: an upload replaces every month end
    // the file covers instead.
    public class WarehouseStockLine
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string ItemNumber { get; set; } = string.Empty;

        [StringLength(60)]
        public string? ItemGroup { get; set; }

        [StringLength(300)]
        public string? ItemNameEn { get; set; }

        [StringLength(300)]
        public string? ItemNameAr { get; set; }

        [StringLength(30)]
        public string? Warehouse { get; set; }

        // "Main store / المستودع الرئيسي": the workbook's own warehouse grouping, English first.
        [StringLength(150)]
        public string? WarehouseGroup { get; set; }

        public decimal Quantity { get; set; }

        public decimal? UnitPrice { get; set; }

        public decimal CostAmount { get; set; }

        // Month end the balance belongs to.
        public DateTime AuditDate { get; set; }
    }
}
