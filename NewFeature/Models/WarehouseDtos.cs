using System;
using System.Collections.Generic;

namespace NewFeature.Models
{
    // One stock line as the Warehouse page lists and edits it.
    public class WarehouseStockLineDto
    {
        public int Id { get; set; }
        public string ItemNumber { get; set; } = string.Empty;
        public string? ItemGroup { get; set; }
        public string? ItemNameEn { get; set; }
        public string? ItemNameAr { get; set; }
        public string? Warehouse { get; set; }
        public string? WarehouseGroup { get; set; }
        public decimal Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal CostAmount { get; set; }
        public DateTime AuditDate { get; set; }
    }

    // The Warehouse KPI workbook ("Warehouse: stock value"): eighteen indicators in three rows of
    // six, plus the detail tables behind its charts. "Latest" is the newest month end uploaded.
    public class WarehouseKpisDto
    {
        public bool HasData { get; set; }
        public DateTime? LatestMonthEnd { get; set; }
        public DateTime? FirstMonthEnd { get; set; }

        // Row 1: stock value and its trend
        public decimal StockValue { get; set; }
        public DateTime? PreviousMonthEnd { get; set; }
        public double? ChangeVsPreviousMonthPercent { get; set; }
        public DateTime? PreviousYearEnd { get; set; }
        public double? ChangeVsPreviousYearEndPercent { get; set; }
        public int CurrentYear { get; set; }
        public decimal? AverageStockCurrentYear { get; set; }
        public int CurrentYearMonths { get; set; }
        public decimal? AverageStockPreviousYear { get; set; }
        public int PreviousYearMonths { get; set; }
        public decimal PeakMonthEndValue { get; set; }
        public DateTime? PeakMonthEnd { get; set; }

        // Row 2: value by warehouse group at the latest month end
        public decimal MainStoreValue { get; set; }
        public decimal CustodyValue { get; set; }
        public decimal GlassValue { get; set; }
        public decimal ToolsValue { get; set; }
        public decimal RepairedPartsValue { get; set; }
        public double CustodySharePercent { get; set; }

        // Row 3: the lines behind the value
        public int StockLines { get; set; }
        public int DistinctItems { get; set; }
        public int WarehousesWithStock { get; set; }
        public int NegativeStockLines { get; set; }
        public decimal NegativeLinesValue { get; set; }
        public int ZeroValueLines { get; set; }

        public List<WarehouseValueItemDto> WarehouseGroups { get; set; } = new();
        public List<WarehouseValueItemDto> ItemGroups { get; set; } = new();
        public List<WarehouseMonthDto> Months { get; set; } = new();
    }

    public class WarehouseValueItemDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public double SharePercent { get; set; }
    }

    public class WarehouseMonthDto
    {
        public DateTime MonthEnd { get; set; }
        public decimal StockValue { get; set; }
        public decimal MainStore { get; set; }
        public decimal Custody { get; set; }
        public int Lines { get; set; }
    }
}
