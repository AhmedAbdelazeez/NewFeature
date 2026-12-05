using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewFeature.Models;
using NewFeature.Services.ExcelImport;
using NewFeature.Services.Repositories;

namespace NewFeature.Services
{
    // Storage / Warehouse department (إدارة التخزين). Its one data source is AX's month-end
    // inventory value report (Rawahel's Warehouse KPI package, "Data" sheet): the Warehouse page
    // uploads it and lists / edits its lines, and the KPIs below follow the package's own
    // "Dashboard" sheet formula by formula.
    public class WarehouseService : IWarehouseService
    {
        // Warehouse-group prefixes the workbook's SUMIFS use ("Main store*", "Custody*", ...).
        private const string GroupMainStore = "Main store";
        private const string GroupCustody = "Custody";
        private const string GroupGlass = "Glass";
        private const string GroupTools = "Tools";
        private const string GroupRepaired = "Repaired";

        private readonly ApplicationDbContext _context;
        private readonly ILogger<WarehouseService> _logger;

        public WarehouseService(ApplicationDbContext context, ILogger<WarehouseService> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region Stock lines: index + CRUD (the Warehouse page)
        public async Task<PagedResultDto<WarehouseStockLineDto>> GetStockLinesPagedAsync(
            int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var query = _context.WarehouseStockLines.AsNoTracking().AsQueryable();
            if (fromDate.HasValue) query = query.Where(l => l.AuditDate >= fromDate.Value.Date);
            if (toDate.HasValue) query = query.Where(l => l.AuditDate < toDate.Value.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(l =>
                    l.ItemNumber.Contains(term) ||
                    (l.ItemNameEn != null && l.ItemNameEn.Contains(term)) ||
                    (l.ItemNameAr != null && l.ItemNameAr.Contains(term)) ||
                    (l.ItemGroup != null && l.ItemGroup.Contains(term)) ||
                    (l.Warehouse != null && l.Warehouse.Contains(term)) ||
                    (l.WarehouseGroup != null && l.WarehouseGroup.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(l => l.AuditDate).ThenBy(l => l.Warehouse).ThenBy(l => l.ItemNumber).ThenBy(l => l.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResultDto<WarehouseStockLineDto>
            {
                Items = items.Select(ToDto).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<WarehouseStockLineDto?> GetStockLineAsync(int id)
        {
            var line = await _context.WarehouseStockLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
            return line == null ? null : ToDto(line);
        }

        public async Task<CrudResult<WarehouseStockLineDto>> CreateStockLineAsync(WarehouseStockLineDto dto)
        {
            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<WarehouseStockLineDto>.Invalid(errors);

            var line = new WarehouseStockLine();
            Apply(dto, line);
            line.WarehouseGroup ??= await KnownGroupForAsync(line.Warehouse);
            _context.WarehouseStockLines.Add(line);
            await _context.SaveChangesAsync();
            return CrudResult<WarehouseStockLineDto>.Ok(ToDto(line));
        }

        public async Task<CrudResult<WarehouseStockLineDto>> UpdateStockLineAsync(int id, WarehouseStockLineDto dto)
        {
            var line = await _context.WarehouseStockLines.FirstOrDefaultAsync(l => l.Id == id);
            if (line == null) return CrudResult<WarehouseStockLineDto>.Missing();

            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<WarehouseStockLineDto>.Invalid(errors);

            Apply(dto, line);
            line.WarehouseGroup ??= await KnownGroupForAsync(line.Warehouse);
            await _context.SaveChangesAsync();
            return CrudResult<WarehouseStockLineDto>.Ok(ToDto(line));
        }

        public async Task<bool> DeleteStockLineAsync(int id)
        {
            var line = await _context.WarehouseStockLines.FirstOrDefaultAsync(l => l.Id == id);
            if (line == null) return false;
            _context.WarehouseStockLines.Remove(line);
            await _context.SaveChangesAsync();
            return true;
        }

        // A line typed in by hand without a group takes the group its warehouse already has.
        private async Task<string?> KnownGroupForAsync(string? warehouse)
        {
            if (string.IsNullOrWhiteSpace(warehouse)) return null;
            return await _context.WarehouseStockLines.AsNoTracking()
                .Where(l => l.Warehouse == warehouse && l.WarehouseGroup != null)
                .OrderByDescending(l => l.AuditDate)
                .Select(l => l.WarehouseGroup)
                .FirstOrDefaultAsync();
        }

        // The single rule set for a stock line, used by the Excel import and the page's form alike.
        // AX exports lines with no warehouse, no unit price and negative quantities (stock issued
        // before it was received), and the workbook counts every one of them, so only the item and
        // the month end are mandatory.
        private static List<FieldErrorDto> Validate(WarehouseStockLineDto dto)
        {
            var errors = new List<FieldErrorDto>();
            if (string.IsNullOrWhiteSpace(dto.ItemNumber)) errors.Add("itemNumber", "رقم الصنف (Item number) مطلوب.");
            if (dto.AuditDate == default)
                errors.Add("auditDate", "تاريخ نهاية الشهر (Audit Date) غير مقروء. استخدم الصيغة يوم/شهر/سنة.");
            return errors;
        }

        private static void Apply(WarehouseStockLineDto dto, WarehouseStockLine line)
        {
            line.ItemNumber = Truncate(dto.ItemNumber, 50);
            line.ItemGroup = TruncateOrNull(dto.ItemGroup, 60);
            line.ItemNameEn = TruncateOrNull(dto.ItemNameEn, 300);
            line.ItemNameAr = TruncateOrNull(dto.ItemNameAr, 300);
            line.Warehouse = TruncateOrNull(dto.Warehouse, 30);
            line.WarehouseGroup = TruncateOrNull(dto.WarehouseGroup, 150);
            line.Quantity = dto.Quantity;
            line.UnitPrice = dto.UnitPrice;
            line.CostAmount = dto.CostAmount;
            line.AuditDate = dto.AuditDate.Date;
        }

        private static WarehouseStockLineDto ToDto(WarehouseStockLine l) => new()
        {
            Id = l.Id,
            ItemNumber = l.ItemNumber,
            ItemGroup = l.ItemGroup,
            ItemNameEn = l.ItemNameEn,
            ItemNameAr = l.ItemNameAr,
            Warehouse = l.Warehouse,
            WarehouseGroup = l.WarehouseGroup,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            CostAmount = l.CostAmount,
            AuditDate = l.AuditDate
        };
        #endregion

        #region KPIs (the package's "Dashboard" sheet)
        public async Task<WarehouseKpisDto> GetWarehouseKpisAsync(DateTime? asOf = null)
        {
            var lines = _context.WarehouseStockLines.AsNoTracking();
            if (asOf.HasValue)
            {
                var cutoff = asOf.Value.Date.AddDays(1);
                lines = lines.Where(l => l.AuditDate < cutoff);
            }

            // Month-end totals: the workbook's trend table and the base of every value comparison.
            var months = await lines
                .GroupBy(l => l.AuditDate)
                .Select(g => new WarehouseMonthDto
                {
                    MonthEnd = g.Key,
                    StockValue = g.Sum(l => l.CostAmount),
                    MainStore = g.Sum(l => l.WarehouseGroup != null && l.WarehouseGroup.StartsWith(GroupMainStore) ? l.CostAmount : 0m),
                    Custody = g.Sum(l => l.WarehouseGroup != null && l.WarehouseGroup.StartsWith(GroupCustody) ? l.CostAmount : 0m),
                    Lines = g.Count()
                })
                .OrderBy(m => m.MonthEnd)
                .ToListAsync();

            var dto = new WarehouseKpisDto { Months = months };
            if (months.Count == 0) return dto;

            var latest = months[^1];
            var latestDate = latest.MonthEnd;
            dto.HasData = true;
            dto.LatestMonthEnd = latestDate;
            dto.FirstMonthEnd = months[0].MonthEnd;
            dto.StockValue = latest.StockValue;

            // "Change vs October": the month end just before the latest one.
            var previousMonthEnd = LastDayOfMonth(latestDate.AddDays(1 - latestDate.Day).AddMonths(-1));
            var previous = months.FirstOrDefault(m => m.MonthEnd == previousMonthEnd);
            dto.PreviousMonthEnd = previousMonthEnd;
            dto.ChangeVsPreviousMonthPercent = ChangePercent(latest.StockValue, previous?.StockValue);

            // "Change vs Dec 2025": the last year end before the latest month.
            var previousYearEnd = new DateTime(latestDate.Year - 1, 12, 31);
            var yearEnd = months.FirstOrDefault(m => m.MonthEnd == previousYearEnd);
            dto.PreviousYearEnd = previousYearEnd;
            dto.ChangeVsPreviousYearEndPercent = ChangePercent(latest.StockValue, yearEnd?.StockValue);

            // Average stock of a year = the sum of its month-end values over the month ends it has
            // (the workbook divides 2026 by 11 and 2025 by 12).
            dto.CurrentYear = latestDate.Year;
            var currentYearMonths = months.Where(m => m.MonthEnd.Year == latestDate.Year).ToList();
            var previousYearMonths = months.Where(m => m.MonthEnd.Year == latestDate.Year - 1).ToList();
            dto.CurrentYearMonths = currentYearMonths.Count;
            dto.PreviousYearMonths = previousYearMonths.Count;
            dto.AverageStockCurrentYear = currentYearMonths.Count > 0 ? currentYearMonths.Sum(m => m.StockValue) / currentYearMonths.Count : null;
            dto.AverageStockPreviousYear = previousYearMonths.Count > 0 ? previousYearMonths.Sum(m => m.StockValue) / previousYearMonths.Count : null;

            var peak = months.OrderByDescending(m => m.StockValue).First();
            dto.PeakMonthEndValue = peak.StockValue;
            dto.PeakMonthEnd = peak.MonthEnd;

            // Everything else describes the latest month end's lines (~3,500 rows).
            var current = await lines
                .Where(l => l.AuditDate == latestDate)
                .Select(l => new { l.ItemNumber, l.ItemGroup, l.Warehouse, l.WarehouseGroup, l.Quantity, l.CostAmount })
                .ToListAsync();

            decimal ValueOfGroup(string prefix) => current
                .Where(l => l.WarehouseGroup != null && l.WarehouseGroup.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .Sum(l => l.CostAmount);

            dto.MainStoreValue = ValueOfGroup(GroupMainStore);
            dto.CustodyValue = ValueOfGroup(GroupCustody);
            dto.GlassValue = ValueOfGroup(GroupGlass);
            dto.ToolsValue = ValueOfGroup(GroupTools);
            dto.RepairedPartsValue = ValueOfGroup(GroupRepaired);
            dto.CustodySharePercent = Share(dto.CustodyValue, dto.StockValue);

            dto.StockLines = current.Count;
            dto.DistinctItems = current.Select(l => l.ItemNumber).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            dto.WarehousesWithStock = current
                .Where(l => !string.IsNullOrWhiteSpace(l.Warehouse))
                .Select(l => l.Warehouse!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            dto.NegativeStockLines = current.Count(l => l.Quantity < 0);
            dto.NegativeLinesValue = current.Where(l => l.Quantity < 0).Sum(l => l.CostAmount);
            dto.ZeroValueLines = current.Count(l => l.CostAmount == 0);

            // Detail table "Warehouse group": the four named groups, everything else as Other.
            var named = new[]
            {
                ("Main store", dto.MainStoreValue), ("Custody", dto.CustodyValue),
                ("Glass", dto.GlassValue), ("Tools", dto.ToolsValue)
            };
            dto.WarehouseGroups = named
                .Select(g => new WarehouseValueItemDto { Label = g.Item1, Value = g.Item2, SharePercent = Share(g.Item2, dto.StockValue) })
                .ToList();
            var otherWarehouses = dto.StockValue - named.Sum(g => g.Item2);
            dto.WarehouseGroups.Add(new WarehouseValueItemDto { Label = "Other", Value = otherWarehouses, SharePercent = Share(otherWarehouses, dto.StockValue) });

            // Detail table "Item group": the five largest groups by value, everything else as Other.
            var byItemGroup = current
                .GroupBy(l => string.IsNullOrWhiteSpace(l.ItemGroup) ? "—" : l.ItemGroup!.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => new { Group = g.Key, Value = g.Sum(l => l.CostAmount) })
                .OrderByDescending(g => g.Value)
                .ToList();
            dto.ItemGroups = byItemGroup.Take(5)
                .Select(g => new WarehouseValueItemDto { Label = g.Group, Value = g.Value, SharePercent = Share(g.Value, dto.StockValue) })
                .ToList();
            var otherItems = dto.StockValue - dto.ItemGroups.Sum(g => g.Value);
            dto.ItemGroups.Add(new WarehouseValueItemDto { Label = "Other", Value = otherItems, SharePercent = Share(otherItems, dto.StockValue) });

            return dto;
        }

        private static DateTime LastDayOfMonth(DateTime anyDayOfMonth) =>
            new DateTime(anyDayOfMonth.Year, anyDayOfMonth.Month, DateTime.DaysInMonth(anyDayOfMonth.Year, anyDayOfMonth.Month));

        private static double? ChangePercent(decimal current, decimal? baseline) =>
            baseline is null or 0m ? null : Math.Round((double)(current / baseline.Value - 1m) * 100, 1, MidpointRounding.AwayFromZero);

        private static double Share(decimal part, decimal whole) =>
            whole == 0 ? 0 : Math.Round((double)(part / whole) * 100, 1, MidpointRounding.AwayFromZero);
        #endregion

        #region Bulk upload (AX inventory value)
        private static readonly Dictionary<string, string> ImportColumnFor = new()
        {
            ["itemNumber"] = "Item number", ["auditDate"] = "Audit Date"
        };

        // Every month end in the file replaces what is stored for that month end, in one
        // transaction: re-uploading a month (or the whole package) never duplicates a line, and a
        // file with only the latest month leaves the earlier months alone.
        public async Task<ExcelImportResultDto> BulkUploadStockAsync(System.IO.Stream excelStream)
        {
            var monthEnds = new HashSet<DateTime>();
            var groupByWarehouse = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int replaced = 0;

            // The full package is ~91,000 lines: change detection on every Add would dominate.
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            _context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.WarehouseStock,
                row =>
                {
                    var dto = new WarehouseStockLineDto
                    {
                        ItemNumber = row.GetString(DepartmentTemplates.WarehouseItemNumber),
                        ItemGroup = row.GetString(DepartmentTemplates.WarehouseItemGroup),
                        ItemNameEn = row.GetString(DepartmentTemplates.WarehouseItemNameEn),
                        ItemNameAr = row.GetString(DepartmentTemplates.WarehouseItemNameAr),
                        Warehouse = row.GetString(DepartmentTemplates.WarehouseCode),
                        WarehouseGroup = row.GetString(DepartmentTemplates.WarehouseGroupName),
                        Quantity = row.GetDecimal(DepartmentTemplates.WarehouseQuantity) ?? 0m,
                        UnitPrice = row.GetDecimal(DepartmentTemplates.WarehouseUnitPrice),
                        CostAmount = row.GetDecimal(DepartmentTemplates.WarehouseCostAmount) ?? 0m,
                        AuditDate = row.GetDate(DepartmentTemplates.WarehouseAuditDate)?.Date ?? default
                    };

                    var errors = Validate(dto);
                    if (errors.Count > 0)
                        return System.Threading.Tasks.Task.FromResult(
                            ExcelRowOutcomeResult.Skipped(errors.Joined(), ImportColumnFor.GetValueOrDefault(errors[0].Field)));

                    var line = new WarehouseStockLine();
                    Apply(dto, line);
                    if (line.WarehouseGroup == null && line.Warehouse != null &&
                        groupByWarehouse.TryGetValue(line.Warehouse, out var group))
                        line.WarehouseGroup = Truncate(group, 150);
                    _context.WarehouseStockLines.Add(line);
                    monthEnds.Add(line.AuditDate);

                    return System.Threading.Tasks.Task.FromResult(ExcelRowOutcomeResult.Inserted());
                },
                async () =>
                {
                    if (monthEnds.Count == 0) return;
                    var dates = monthEnds.ToList();

                    await using var tx = await _context.Database.BeginTransactionAsync();
                    replaced = await _context.WarehouseStockLines
                        .Where(l => dates.Contains(l.AuditDate))
                        .ExecuteDeleteAsync();
                    _context.ChangeTracker.DetectChanges();
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                },
                _logger,
                workbook => ReadWarehouseGroups(workbook, groupByWarehouse));

            if (result.Success && monthEnds.Count > 0)
            {
                var first = monthEnds.Min();
                var last = monthEnds.Max();
                result.Message += monthEnds.Count == 1
                    ? $" تم استبدال أرصدة نهاية شهر {last:dd/MM/yyyy}"
                    : $" تم استبدال أرصدة {monthEnds.Count} نهاية شهر من {first:dd/MM/yyyy} إلى {last:dd/MM/yyyy}";
                result.Message += replaced > 0 ? $" ({replaced:N0} سطر كان مسجلاً سابقاً)." : ".";
            }

            return result;
        }

        // The package's "Warehouses" sheet (Warehouse → Warehouse Group) backs the Data sheet's
        // lookup formula; a Data sheet saved without that column still gets its groups from it.
        private static void ReadWarehouseGroups(IXLWorkbook workbook, Dictionary<string, string> groups)
        {
            var sheet = workbook.Worksheets.FirstOrDefault(ws =>
                ws.Name.Trim().Equals("Warehouses", StringComparison.OrdinalIgnoreCase));
            if (sheet == null) return;

            foreach (var row in sheet.RowsUsed().Skip(1))
            {
                var code = row.Cell(1).GetString().Trim();
                var group = row.Cell(2).GetString().Trim();
                if (code.Length > 0 && group.Length > 0) groups[code] = group;
            }
        }
        #endregion

        private static string Truncate(string? value, int maxLength)
        {
            var trimmed = (value ?? string.Empty).Trim();
            return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
        }

        private static string? TruncateOrNull(string? value, int maxLength)
        {
            var trimmed = Truncate(value, maxLength);
            return trimmed.Length == 0 ? null : trimmed;
        }
    }
}
