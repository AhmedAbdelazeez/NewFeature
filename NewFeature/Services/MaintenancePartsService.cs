using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewFeature.Models;
using NewFeature.Services.ExcelImport;
using NewFeature.Services.Repositories;

namespace NewFeature.Services
{
    public interface IMaintenancePartsService
    {
        Task<PagedResultDto<MaintenancePartLineDto>> GetLinesPagedAsync(int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate);
        Task<MaintenancePartLineDto?> GetLineAsync(int id);
        Task<CrudResult<MaintenancePartLineDto>> CreateLineAsync(MaintenancePartLineDto dto);
        Task<CrudResult<MaintenancePartLineDto>> UpdateLineAsync(int id, MaintenancePartLineDto dto);
        Task<bool> DeleteLineAsync(int id);

        Task<MaintenancePartsKpisDto> GetKpisAsync(DateTime? asOf = null);
        Task<ExcelImportResultDto> BulkUploadAsync(System.IO.Stream excelStream);
    }

    // Maintenance department (إدارة الصيانة): AX's project item journal for workshop work orders
    // (Rawahel's "Maintenance: parts and materials" KPI package). The Maintenance page uploads it
    // and lists / edits its lines; the KPIs follow the package's "Dashboard" sheet formula by
    // formula.
    public class MaintenancePartsService : IMaintenancePartsService
    {
        // Category prefixes the workbook's SUMIFS use ("طارئة*", "دورية*", ...).
        private const string CategoryEmergency = "طارئة";
        private const string CategoryPeriodic = "دورية";
        private const string CategoryAccident = "حوادث";
        private const string CategoryTyres = "كفرات";
        private const string CategoryBatteries = "بطاريات";
        private const string CategoryRenewal = "تجديد";

        private readonly ApplicationDbContext _context;
        private readonly ILogger<MaintenancePartsService> _logger;

        public MaintenancePartsService(ApplicationDbContext context, ILogger<MaintenancePartsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region Lines: index + CRUD (the Maintenance page)
        public async Task<PagedResultDto<MaintenancePartLineDto>> GetLinesPagedAsync(
            int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var query = _context.MaintenancePartLines.AsNoTracking().AsQueryable();
            if (fromDate.HasValue) query = query.Where(l => l.Date >= fromDate.Value.Date);
            if (toDate.HasValue) query = query.Where(l => l.Date < toDate.Value.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(l =>
                    l.WorkOrder.Contains(term) ||
                    l.ObjectCode.Contains(term) ||
                    (l.ObjectType != null && l.ObjectType.Contains(term)) ||
                    (l.ItemNumber != null && l.ItemNumber.Contains(term)) ||
                    (l.ItemName != null && l.ItemName.Contains(term)) ||
                    (l.ItemName2 != null && l.ItemName2.Contains(term)) ||
                    (l.Category != null && l.Category.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(l => l.Date).ThenBy(l => l.WorkOrder).ThenBy(l => l.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResultDto<MaintenancePartLineDto>
            {
                Items = items.Select(ToDto).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<MaintenancePartLineDto?> GetLineAsync(int id)
        {
            var line = await _context.MaintenancePartLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
            return line == null ? null : ToDto(line);
        }

        public async Task<CrudResult<MaintenancePartLineDto>> CreateLineAsync(MaintenancePartLineDto dto)
        {
            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<MaintenancePartLineDto>.Invalid(errors);

            var line = new MaintenancePartLine();
            Apply(dto, line);
            // A line typed in by hand starts a work order only if no other line has it yet.
            line.StartsWorkOrder = !await _context.MaintenancePartLines.AnyAsync(l => l.WorkOrder == line.WorkOrder);
            _context.MaintenancePartLines.Add(line);
            await _context.SaveChangesAsync();
            return CrudResult<MaintenancePartLineDto>.Ok(ToDto(line));
        }

        public async Task<CrudResult<MaintenancePartLineDto>> UpdateLineAsync(int id, MaintenancePartLineDto dto)
        {
            var line = await _context.MaintenancePartLines.FirstOrDefaultAsync(l => l.Id == id);
            if (line == null) return CrudResult<MaintenancePartLineDto>.Missing();

            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<MaintenancePartLineDto>.Invalid(errors);

            var oldWorkOrder = line.WorkOrder;
            var startedOldWorkOrder = line.StartsWorkOrder;
            Apply(dto, line);
            if (!string.Equals(oldWorkOrder, line.WorkOrder, StringComparison.OrdinalIgnoreCase))
            {
                line.StartsWorkOrder = !await _context.MaintenancePartLines.AnyAsync(l => l.Id != id && l.WorkOrder == line.WorkOrder);
                if (startedOldWorkOrder) await HandOverWorkOrderStartAsync(oldWorkOrder, id);
            }
            await _context.SaveChangesAsync();
            return CrudResult<MaintenancePartLineDto>.Ok(ToDto(line));
        }

        public async Task<bool> DeleteLineAsync(int id)
        {
            var line = await _context.MaintenancePartLines.FirstOrDefaultAsync(l => l.Id == id);
            if (line == null) return false;
            _context.MaintenancePartLines.Remove(line);
            if (line.StartsWorkOrder) await HandOverWorkOrderStartAsync(line.WorkOrder, id);
            await _context.SaveChangesAsync();
            return true;
        }

        // When the line that started a work order leaves it, the work order's next line takes the
        // flag over, so the work-order count stays right.
        private async System.Threading.Tasks.Task HandOverWorkOrderStartAsync(string workOrder, int leavingId)
        {
            var remaining = await _context.MaintenancePartLines
                .Where(l => l.WorkOrder == workOrder && l.Id != leavingId)
                .OrderBy(l => l.Id)
                .ToListAsync();
            if (remaining.Count > 0 && !remaining.Any(l => l.StartsWorkOrder))
                remaining[0].StartsWorkOrder = true;
        }

        // The single rule set for a parts line, used by the Excel import and the page's form alike.
        // AX exports lines without an item group, a category or a cost, and the workbook counts all
        // of them, so only the object, the work order and the date are mandatory.
        private static List<FieldErrorDto> Validate(MaintenancePartLineDto dto)
        {
            var errors = new List<FieldErrorDto>();
            if (string.IsNullOrWhiteSpace(dto.ObjectCode)) errors.Add("objectCode", "رقم الحافلة / الأصل (Object) مطلوب.");
            if (string.IsNullOrWhiteSpace(dto.WorkOrder)) errors.Add("workOrder", "رقم أمر العمل (Work order) مطلوب.");
            if (dto.Date == default) errors.Add("date", "التاريخ (Date) غير مقروء. استخدم الصيغة يوم/شهر/سنة.");
            return errors;
        }

        private static void Apply(MaintenancePartLineDto dto, MaintenancePartLine line)
        {
            line.ObjectCode = Truncate(dto.ObjectCode, 30);
            line.ObjectName = TruncateOrNull(dto.ObjectName, 60);
            line.ObjectType = TruncateOrNull(dto.ObjectType, 60);
            line.WorkOrder = Truncate(dto.WorkOrder, 30);
            line.Date = dto.Date.Date;
            line.ActualKm = dto.ActualKm;
            line.Category = TruncateOrNull(dto.Category, 60);
            line.FaultType = TruncateOrNull(dto.FaultType, 60);
            line.ItemNumber = TruncateOrNull(dto.ItemNumber, 60);
            line.ItemName = TruncateOrNull(dto.ItemName, 250);
            line.ItemName2 = TruncateOrNull(dto.ItemName2, 250);
            line.Quantity = dto.Quantity;
            line.ProductionPool = TruncateOrNull(dto.ProductionPool, 40);
            line.JournalType = TruncateOrNull(dto.JournalType, 30);
            line.ItemGroup = TruncateOrNull(dto.ItemGroup, 40);
            line.CostValue = dto.CostValue;
            line.UserId = TruncateOrNull(dto.UserId, 30);
        }

        private static MaintenancePartLineDto ToDto(MaintenancePartLine l) => new()
        {
            Id = l.Id,
            ObjectCode = l.ObjectCode,
            ObjectName = l.ObjectName,
            ObjectType = l.ObjectType,
            WorkOrder = l.WorkOrder,
            Date = l.Date,
            ActualKm = l.ActualKm,
            Category = l.Category,
            FaultType = l.FaultType,
            ItemNumber = l.ItemNumber,
            ItemName = l.ItemName,
            ItemName2 = l.ItemName2,
            Quantity = l.Quantity,
            ProductionPool = l.ProductionPool,
            JournalType = l.JournalType,
            ItemGroup = l.ItemGroup,
            CostValue = l.CostValue,
            UserId = l.UserId,
            Spend = l.CostValue.HasValue ? -l.CostValue.Value : null
        };
        #endregion

        #region KPIs (the package's "Dashboard" sheet)
        public async Task<MaintenancePartsKpisDto> GetKpisAsync(DateTime? asOf = null)
        {
            var lines = _context.MaintenancePartLines.AsNoTracking();
            if (asOf.HasValue)
            {
                var cutoff = asOf.Value.Date.AddDays(1);
                lines = lines.Where(l => l.Date < cutoff);
            }

            // Spend = "Cost (SAR)" = -Cost Value; a blank cost counts as nothing.
            var months = await lines
                .GroupBy(l => new { l.Date.Year, l.Date.Month })
                .Select(g => new MaintenanceMonthDto
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Spend = -g.Sum(l => l.CostValue ?? 0m),
                    WorkOrders = g.Sum(l => l.StartsWorkOrder ? 1 : 0),
                    Lines = g.Count()
                })
                .ToListAsync();
            months = months.OrderBy(m => m.Year).ThenBy(m => m.Month).ToList();

            var dto = new MaintenancePartsKpisDto { Months = months };
            if (months.Count == 0) return dto;

            dto.HasData = true;
            dto.FirstDate = await lines.MinAsync(l => l.Date);
            dto.LastDate = await lines.MaxAsync(l => l.Date);

            // Row 1
            dto.TotalSpend = months.Sum(m => m.Spend);
            dto.WorkOrders = months.Sum(m => m.WorkOrders);
            dto.ItemLines = months.Sum(m => m.Lines);
            dto.SpendPerWorkOrder = dto.WorkOrders > 0 ? dto.TotalSpend / dto.WorkOrders : 0m;

            var last = dto.LastDate.Value;
            dto.CurrentYear = last.Year;
            dto.PreviousYear = last.Year - 1;
            dto.ComparedThroughMonth = last.Month;
            dto.SpendCurrentYear = months.Where(m => m.Year == dto.CurrentYear).Sum(m => m.Spend);
            dto.SpendPreviousYear = months.Where(m => m.Year == dto.PreviousYear).Sum(m => m.Spend);
            // "Change vs Jan-Nov 2025": this year so far against the same months last year.
            var previousSamePeriod = months.Where(m => m.Year == dto.PreviousYear && m.Month <= last.Month).Sum(m => m.Spend);
            dto.ChangeVsSamePeriodPercent = previousSamePeriod == 0m || !months.Any(m => m.Year == dto.PreviousYear)
                ? null
                : Math.Round((double)(dto.SpendCurrentYear / previousSamePeriod - 1m) * 100, 1, MidpointRounding.AwayFromZero);

            // Row 2: by category
            var byCategory = (await lines
                    .GroupBy(l => l.Category)
                    .Select(g => new { Category = g.Key, Spend = -g.Sum(l => l.CostValue ?? 0m) })
                    .ToListAsync())
                .Select(g => (Label: g.Category ?? "—", g.Spend))
                .ToList();
            decimal CategorySpend(string prefix) => byCategory
                .Where(c => c.Label.TrimStart().StartsWith(prefix, StringComparison.Ordinal))
                .Sum(c => c.Spend);

            dto.EmergencySharePercent = Share(CategorySpend(CategoryEmergency), dto.TotalSpend);
            dto.PeriodicSharePercent = Share(CategorySpend(CategoryPeriodic), dto.TotalSpend);
            dto.AccidentRepairs = CategorySpend(CategoryAccident);
            dto.Tyres = CategorySpend(CategoryTyres);
            dto.Batteries = CategorySpend(CategoryBatteries);
            dto.Renewal = CategorySpend(CategoryRenewal);
            dto.Categories = TopFive(byCategory, dto.TotalSpend);

            // Row 3
            dto.ReturnedToWarehouse = await lines.Where(l => l.Quantity >= 0).SumAsync(l => l.CostValue ?? 0m);
            dto.LinesWithoutCost = await lines.CountAsync(l => l.CostValue == null);
            dto.DistinctItems = await lines.Where(l => l.ItemNumber != null).Select(l => l.ItemNumber).Distinct().CountAsync();

            // "Buses serviced": objects that are buses in the fleet register (an object code is a
            // bus's company serial), and "spend per bus" is their spend over that count.
            var byObject = await lines
                .GroupBy(l => l.ObjectCode)
                .Select(g => new
                {
                    Object = g.Key,
                    Type = g.Max(l => l.ObjectType),
                    Spend = -g.Sum(l => l.CostValue ?? 0m),
                    WorkOrders = g.Sum(l => l.StartsWorkOrder ? 1 : 0)
                })
                .ToListAsync();
            var fleetBuses = (await _context.Vehicles.AsNoTracking()
                    .Where(v => v.FleetCategory == "Bus" && !v.RemovedFromRegister && v.BusNumber != null)
                    .Select(v => v.BusNumber!)
                    .ToListAsync())
                .Select(NormalizeSerial)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var busObjects = byObject.Where(o => fleetBuses.Contains(NormalizeSerial(o.Object))).ToList();
            dto.BusesServiced = busObjects.Count;
            dto.SpendPerBus = busObjects.Count > 0 ? busObjects.Sum(o => o.Spend) / busObjects.Count : 0m;
            dto.TopBuses = busObjects
                .OrderByDescending(o => o.Spend)
                .Take(10)
                .Select(o => new MaintenanceBusSpendDto { Bus = o.Object, BusType = o.Type, Spend = o.Spend, WorkOrders = o.WorkOrders })
                .ToList();

            // Detail tables: vehicle system (AX production pool) and item group
            var bySystem = (await lines
                    .GroupBy(l => l.ProductionPool)
                    .Select(g => new { Key = g.Key, Spend = -g.Sum(l => l.CostValue ?? 0m) })
                    .ToListAsync())
                .Select(g => (Label: g.Key ?? "—", g.Spend)).ToList();
            dto.VehicleSystems = TopFive(bySystem, dto.TotalSpend);

            var byItemGroup = (await lines
                    .GroupBy(l => l.ItemGroup)
                    .Select(g => new { Key = g.Key, Spend = -g.Sum(l => l.CostValue ?? 0m) })
                    .ToListAsync())
                .Select(g => (Label: g.Key ?? "—", g.Spend)).ToList();
            dto.ItemGroups = TopFive(byItemGroup, dto.TotalSpend);

            return dto;
        }

        // The workbook's detail tables: the five largest by spend, everything else as "Other".
        private static List<MaintenanceSpendItemDto> TopFive(List<(string Label, decimal Spend)> rows, decimal total)
        {
            var top = rows.OrderByDescending(r => r.Spend).Take(5)
                .Select(r => new MaintenanceSpendItemDto { Label = r.Label, Spend = r.Spend, SharePercent = Share(r.Spend, total) })
                .ToList();
            var other = total - top.Sum(t => t.Spend);
            top.Add(new MaintenanceSpendItemDto { Label = "Other", Spend = other, SharePercent = Share(other, total) });
            return top;
        }

        private static string NormalizeSerial(string serial)
        {
            var trimmed = serial.Trim().TrimStart('0');
            return trimmed.Length == 0 ? "0" : trimmed;
        }

        private static double Share(decimal part, decimal whole) =>
            whole == 0 ? 0 : Math.Round((double)(part / whole) * 100, 1, MidpointRounding.AwayFromZero);
        #endregion

        #region Bulk upload (AX project item journal)
        private static readonly Dictionary<string, string> ImportColumnFor = new()
        {
            ["objectCode"] = "Object", ["workOrder"] = "Work order", ["date"] = "Date"
        };

        // Every line of the file is a parts line, so an upload replaces the period it covers: every
        // stored line from the file's first date to its last is deleted and the file's lines take
        // their place, in one transaction. Re-uploading a month never duplicates anything.
        public async Task<ExcelImportResultDto> BulkUploadAsync(System.IO.Stream excelStream)
        {
            DateTime? firstDay = null, lastDay = null;
            string? previousWorkOrder = null;
            int replaced = 0;

            // The full package is ~95,000 lines: change detection on every Add would dominate.
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            _context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.MaintenanceParts,
                row =>
                {
                    var dto = new MaintenancePartLineDto
                    {
                        ObjectCode = row.GetString(DepartmentTemplates.PartsObject),
                        ObjectName = row.GetString(DepartmentTemplates.PartsObjectName),
                        ObjectType = row.GetString(DepartmentTemplates.PartsObjectType),
                        WorkOrder = row.GetString(DepartmentTemplates.PartsWorkOrder),
                        Date = row.GetDate(DepartmentTemplates.PartsDate)?.Date ?? default,
                        ActualKm = row.GetDecimal(DepartmentTemplates.PartsActualKm),
                        Category = row.GetString(DepartmentTemplates.PartsCategory),
                        FaultType = row.GetString(DepartmentTemplates.PartsFaultType),
                        ItemNumber = row.GetString(DepartmentTemplates.PartsItemNumber),
                        ItemName = row.GetString(DepartmentTemplates.PartsItemName),
                        ItemName2 = row.GetString(DepartmentTemplates.PartsItemName2),
                        Quantity = row.GetDecimal(DepartmentTemplates.PartsQuantity) ?? 0m,
                        ProductionPool = row.GetString(DepartmentTemplates.PartsProductionPool),
                        JournalType = row.GetString(DepartmentTemplates.PartsJournalType),
                        ItemGroup = row.GetString(DepartmentTemplates.PartsItemGroup),
                        CostValue = row.GetDecimal(DepartmentTemplates.PartsCostValue),
                        UserId = row.GetString(DepartmentTemplates.PartsUserId)
                    };

                    // The workbook's "New work order" = IF(this work order <> the row above's, 1, 0).
                    var startsWorkOrder = !string.Equals(dto.WorkOrder, previousWorkOrder, StringComparison.Ordinal);
                    previousWorkOrder = dto.WorkOrder;

                    var errors = Validate(dto);
                    if (errors.Count > 0)
                        return System.Threading.Tasks.Task.FromResult(
                            ExcelRowOutcomeResult.Skipped(errors.Joined(), ImportColumnFor.GetValueOrDefault(errors[0].Field)));

                    var line = new MaintenancePartLine();
                    Apply(dto, line);
                    line.StartsWorkOrder = startsWorkOrder;
                    _context.MaintenancePartLines.Add(line);

                    var day = line.Date;
                    if (firstDay == null || day < firstDay) firstDay = day;
                    if (lastDay == null || day > lastDay) lastDay = day;

                    return System.Threading.Tasks.Task.FromResult(ExcelRowOutcomeResult.Inserted());
                },
                async () =>
                {
                    if (firstDay == null || lastDay == null) return;
                    var from = firstDay.Value;
                    var to = lastDay.Value.AddDays(1);

                    await using var tx = await _context.Database.BeginTransactionAsync();
                    replaced = await _context.MaintenancePartLines
                        .Where(l => l.Date >= from && l.Date < to)
                        .ExecuteDeleteAsync();
                    _context.ChangeTracker.DetectChanges();
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                },
                _logger);

            if (result.Success && firstDay != null)
            {
                result.Message += $" تم استبدال سطور الفترة من {firstDay:dd/MM/yyyy} إلى {lastDay:dd/MM/yyyy}"
                                  + (replaced > 0 ? $" ({replaced:N0} سطر كان مسجلاً سابقاً)." : ".");
            }

            return result;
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
