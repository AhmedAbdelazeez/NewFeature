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
    public interface ISalesOrdersService
    {
        Task<PagedResultDto<SalesOrderLineDto>> GetLinesPagedAsync(int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate);
        Task<SalesOrderLineDto?> GetLineAsync(int id);
        Task<CrudResult<SalesOrderLineDto>> CreateLineAsync(SalesOrderLineDto dto);
        Task<CrudResult<SalesOrderLineDto>> UpdateLineAsync(int id, SalesOrderLineDto dto);
        Task<bool> DeleteLineAsync(int id);

        Task<SalesOrdersKpisDto> GetKpisAsync(DateTime? asOf = null);
        Task<ExcelImportResultDto> BulkUploadAsync(System.IO.Stream excelStream);
    }

    // Sales department (إدارة المبيعات): AX rent order lines (Rawahel's "Sales: rent orders" KPI
    // package). The Sales page uploads them and lists / edits them; the KPIs follow the package's
    // "Dashboard" sheet formula by formula.
    public class SalesOrdersService : ISalesOrdersService
    {
        private const string StatusInvoiced = "Invoiced";
        private const string StatusOpen = "Open order";
        private const string InternalCustomer = "XX";

        private readonly ApplicationDbContext _context;
        private readonly ILogger<SalesOrdersService> _logger;

        public SalesOrdersService(ApplicationDbContext context, ILogger<SalesOrdersService> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region Lines: index + CRUD (the Sales page)
        public async Task<PagedResultDto<SalesOrderLineDto>> GetLinesPagedAsync(
            int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var query = _context.SalesOrderLines.AsNoTracking().AsQueryable();
            if (fromDate.HasValue) query = query.Where(l => l.DeliveryDate >= fromDate.Value.Date);
            if (toDate.HasValue) query = query.Where(l => l.DeliveryDate < toDate.Value.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(l =>
                    l.RentOrderNo.Contains(term) ||
                    l.CustomerCode.Contains(term) ||
                    (l.CustomerName != null && l.CustomerName.Contains(term)) ||
                    (l.Direction != null && l.Direction.Contains(term)) ||
                    (l.DirectionName != null && l.DirectionName.Contains(term)) ||
                    (l.SalesPool != null && l.SalesPool.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(l => l.DeliveryDate).ThenBy(l => l.RentOrderNo).ThenBy(l => l.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResultDto<SalesOrderLineDto>
            {
                Items = items.Select(ToDto).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<SalesOrderLineDto?> GetLineAsync(int id)
        {
            var line = await _context.SalesOrderLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
            return line == null ? null : ToDto(line);
        }

        public async Task<CrudResult<SalesOrderLineDto>> CreateLineAsync(SalesOrderLineDto dto)
        {
            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<SalesOrderLineDto>.Invalid(errors);

            var line = new SalesOrderLine();
            Apply(dto, line);
            _context.SalesOrderLines.Add(line);
            await _context.SaveChangesAsync();
            return CrudResult<SalesOrderLineDto>.Ok(ToDto(line));
        }

        public async Task<CrudResult<SalesOrderLineDto>> UpdateLineAsync(int id, SalesOrderLineDto dto)
        {
            var line = await _context.SalesOrderLines.FirstOrDefaultAsync(l => l.Id == id);
            if (line == null) return CrudResult<SalesOrderLineDto>.Missing();

            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<SalesOrderLineDto>.Invalid(errors);

            Apply(dto, line);
            await _context.SaveChangesAsync();
            return CrudResult<SalesOrderLineDto>.Ok(ToDto(line));
        }

        public async Task<bool> DeleteLineAsync(int id)
        {
            var line = await _context.SalesOrderLines.FirstOrDefaultAsync(l => l.Id == id);
            if (line == null) return false;
            _context.SalesOrderLines.Remove(line);
            await _context.SaveChangesAsync();
            return true;
        }

        // The single rule set for an order line, used by the Excel import and the page's form alike.
        // AX exports lines with a zero amount, no route name or no sales pool, and the workbook counts
        // all of them, so only the date, the order and the customer are mandatory.
        private static List<FieldErrorDto> Validate(SalesOrderLineDto dto)
        {
            var errors = new List<FieldErrorDto>();
            if (dto.DeliveryDate == default) errors.Add("deliveryDate", "تاريخ التنفيذ (DELV. Date) غير مقروء. استخدم الصيغة يوم/شهر/سنة.");
            if (string.IsNullOrWhiteSpace(dto.RentOrderNo)) errors.Add("rentOrderNo", "رقم أمر الإيجار (Rent Order NO.) مطلوب.");
            if (string.IsNullOrWhiteSpace(dto.CustomerCode)) errors.Add("customerCode", "رقم العميل (Customer) مطلوب.");
            return errors;
        }

        private static void Apply(SalesOrderLineDto dto, SalesOrderLine line)
        {
            line.DeliveryDate = dto.DeliveryDate.Date;
            line.RentOrderNo = Truncate(dto.RentOrderNo, 30);
            line.CustomerCode = Truncate(dto.CustomerCode, 20);
            line.CustomerName = TruncateOrNull(dto.CustomerName, 150);
            line.Direction = TruncateOrNull(dto.Direction, 30);
            line.DirectionName = TruncateOrNull(dto.DirectionName, 150);
            line.Adult = dto.Adult;
            line.Quantity = dto.Quantity;
            line.CompletedBuses = dto.CompletedBuses;
            line.Amount = dto.Amount;
            line.LineStatus = TruncateOrNull(dto.LineStatus, 20);
            line.SalesPool = TruncateOrNull(dto.SalesPool, 30);
        }

        private static SalesOrderLineDto ToDto(SalesOrderLine l) => new()
        {
            Id = l.Id,
            DeliveryDate = l.DeliveryDate,
            RentOrderNo = l.RentOrderNo,
            CustomerCode = l.CustomerCode,
            CustomerName = l.CustomerName,
            Direction = l.Direction,
            DirectionName = l.DirectionName,
            Adult = l.Adult,
            Quantity = l.Quantity,
            CompletedBuses = l.CompletedBuses,
            Amount = l.Amount,
            LineStatus = l.LineStatus,
            SalesPool = l.SalesPool
        };
        #endregion

        #region KPIs (the package's "Dashboard" sheet)
        public async Task<SalesOrdersKpisDto> GetKpisAsync(DateTime? asOf = null)
        {
            var lines = _context.SalesOrderLines.AsNoTracking();
            if (asOf.HasValue)
            {
                var cutoff = asOf.Value.Date.AddDays(1);
                lines = lines.Where(l => l.DeliveryDate < cutoff);
            }

            var months = await lines
                .GroupBy(l => new { l.DeliveryDate.Year, l.DeliveryDate.Month })
                .Select(g => new SalesMonthDto
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Sales = g.Sum(l => l.Amount),
                    CompletedBuses = g.Sum(l => l.CompletedBuses),
                    Lines = g.Count()
                })
                .ToListAsync();
            months = months.OrderBy(m => m.Year).ThenBy(m => m.Month).ToList();

            var dto = new SalesOrdersKpisDto { Months = months };
            if (months.Count == 0) return dto;

            dto.HasData = true;
            dto.FirstDate = await lines.MinAsync(l => l.DeliveryDate);
            dto.LastDate = await lines.MaxAsync(l => l.DeliveryDate);
            var last = dto.LastDate.Value;
            dto.CurrentYear = last.Year;
            dto.PreviousYear = last.Year - 1;
            dto.ComparedThroughMonth = last.Month;

            // Row 1: sales
            dto.TotalSales = months.Sum(m => m.Sales);
            dto.SalesCurrentYear = months.Where(m => m.Year == dto.CurrentYear).Sum(m => m.Sales);
            dto.SalesPreviousYear = months.Where(m => m.Year == dto.PreviousYear).Sum(m => m.Sales);
            // "Sales Jan-Nov 2025" and "Growth": this year so far against the same months last year.
            dto.SalesPreviousSamePeriod = months.Where(m => m.Year == dto.PreviousYear && m.Month <= last.Month).Sum(m => m.Sales);
            dto.GrowthPercent = dto.SalesPreviousSamePeriod == 0m
                ? null
                : Math.Round((double)(dto.SalesCurrentYear / dto.SalesPreviousSamePeriod - 1m) * 100, 1, MidpointRounding.AwayFromZero);
            // "Avg monthly sales 2026" = this year's sales over the months elapsed (Jan..last month).
            dto.AverageMonthlyCurrentYear = dto.SalesCurrentYear / last.Month;

            var byStatus = (await lines
                    .GroupBy(l => l.LineStatus)
                    .Select(g => new { Status = g.Key, Sales = g.Sum(l => l.Amount), Lines = g.Count() })
                    .ToListAsync());
            var invoiced = byStatus.Where(s => s.Status == StatusInvoiced).Sum(s => s.Sales);
            dto.InvoicedSharePercent = Share(invoiced, dto.TotalSales);
            dto.Statuses = byStatus
                .OrderByDescending(s => s.Sales)
                .Select(s => new SalesAmountItemDto { Label = s.Status ?? "—", Sales = s.Sales, SharePercent = Share(s.Sales, dto.TotalSales) })
                .ToList();

            // Row 2: buses and lines
            dto.CompletedBuses = months.Sum(m => m.CompletedBuses);
            dto.BusesOrdered = await lines.SumAsync(l => l.Quantity);
            dto.FulfilmentRatePercent = Share(dto.CompletedBuses, dto.BusesOrdered);
            dto.SalesPerCompletedBus = dto.CompletedBuses == 0 ? 0m : dto.TotalSales / dto.CompletedBuses;
            dto.OrderLines = months.Sum(m => m.Lines);
            dto.OpenOrderLines = byStatus.Where(s => s.Status == StatusOpen).Sum(s => s.Lines);

            // Row 3: open orders and reach
            dto.OpenOrderValue = byStatus.Where(s => s.Status == StatusOpen).Sum(s => s.Sales);
            dto.Customers = await lines.Where(l => l.CustomerCode != InternalCustomer).Select(l => l.CustomerCode).Distinct().CountAsync();
            dto.RoutesSold = await lines.Where(l => l.Direction != null).Select(l => l.Direction).Distinct().CountAsync();
            dto.SalesPools = await lines.Where(l => l.SalesPool != null).Select(l => l.SalesPool).Distinct().CountAsync();
            dto.InternalLines = await lines.CountAsync(l => l.CustomerCode == InternalCustomer);

            var byCustomer = (await lines
                    .GroupBy(l => l.CustomerName)
                    .Select(g => new { Name = g.Key, Sales = g.Sum(l => l.Amount) })
                    .ToListAsync())
                .Select(c => (Label: c.Name ?? "—", c.Sales))
                .ToList();
            dto.TopCustomers = TopFive(byCustomer, dto.TotalSales);
            var top = byCustomer.OrderByDescending(c => c.Sales).FirstOrDefault();
            dto.TopCustomer = top.Label;
            dto.TopCustomerSharePercent = Share(top.Sales, dto.TotalSales);

            // Detail tables: sales pool overall and by year
            var byPoolYear = await lines
                .GroupBy(l => new { l.SalesPool, l.DeliveryDate.Year })
                .Select(g => new { g.Key.SalesPool, g.Key.Year, Sales = g.Sum(l => l.Amount) })
                .ToListAsync();
            var byPool = byPoolYear
                .GroupBy(p => p.SalesPool)
                .Select(g => (Label: g.Key ?? "—", Sales: g.Sum(p => p.Sales)))
                .ToList();
            dto.Pools = TopFive(byPool, dto.TotalSales);
            dto.PoolsByYear = byPoolYear
                .GroupBy(p => p.SalesPool)
                .Select(g => new SalesPoolYearDto
                {
                    Pool = g.Key ?? "—",
                    SalesPreviousYear = g.Where(p => p.Year == dto.PreviousYear).Sum(p => p.Sales),
                    SalesCurrentYear = g.Where(p => p.Year == dto.CurrentYear).Sum(p => p.Sales),
                    Total = g.Sum(p => p.Sales)
                })
                .Where(p => p.Total != 0)
                .OrderByDescending(p => p.Total)
                .ToList();
            foreach (var p in dto.PoolsByYear) p.SharePercent = Share(p.Total, dto.TotalSales);

            return dto;
        }

        // The workbook's detail tables: the five largest by sales, everything else as "Other".
        private static List<SalesAmountItemDto> TopFive(List<(string Label, decimal Sales)> rows, decimal total)
        {
            var top = rows.OrderByDescending(r => r.Sales).Take(5)
                .Select(r => new SalesAmountItemDto { Label = r.Label, Sales = r.Sales, SharePercent = Share(r.Sales, total) })
                .ToList();
            var other = total - top.Sum(t => t.Sales);
            top.Add(new SalesAmountItemDto { Label = "Other", Sales = other, SharePercent = Share(other, total) });
            return top;
        }

        private static double Share(decimal part, decimal whole) =>
            whole == 0 ? 0 : Math.Round((double)(part / whole) * 100, 1, MidpointRounding.AwayFromZero);
        #endregion

        #region Bulk upload (AX rent order lines)
        private static readonly Dictionary<string, string> ImportColumnFor = new()
        {
            ["deliveryDate"] = "DELV. Date", ["rentOrderNo"] = "Rent Order NO.", ["customerCode"] = "Customer"
        };

        // Every line of the file is an order line, so an upload replaces the period it covers: every
        // stored line from the file's first delivery date to its last is deleted and the file's
        // lines take their place, in one transaction. Re-uploading a month never duplicates anything.
        public async Task<ExcelImportResultDto> BulkUploadAsync(System.IO.Stream excelStream)
        {
            DateTime? firstDay = null, lastDay = null;
            int replaced = 0;

            // The full package is ~136,000 lines: change detection on every Add would dominate.
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            _context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.SalesOrders,
                row =>
                {
                    var dto = new SalesOrderLineDto
                    {
                        DeliveryDate = row.GetDate(DepartmentTemplates.OrderDeliveryDate)?.Date ?? default,
                        RentOrderNo = row.GetString(DepartmentTemplates.OrderRentOrderNo) ?? string.Empty,
                        CustomerCode = row.GetString(DepartmentTemplates.OrderCustomer) ?? string.Empty,
                        CustomerName = row.GetString(DepartmentTemplates.OrderCustomerName),
                        Direction = row.GetString(DepartmentTemplates.OrderDirection),
                        DirectionName = row.GetString(DepartmentTemplates.OrderDirectionName),
                        Adult = row.GetDecimal(DepartmentTemplates.OrderAdult),
                        Quantity = row.GetDecimal(DepartmentTemplates.OrderQuantity) ?? 0m,
                        CompletedBuses = row.GetDecimal(DepartmentTemplates.OrderCompletedBuses) ?? 0m,
                        Amount = row.GetDecimal(DepartmentTemplates.OrderAmount) ?? 0m,
                        LineStatus = row.GetString(DepartmentTemplates.OrderLineStatus),
                        SalesPool = row.GetString(DepartmentTemplates.OrderSalesPool)
                    };

                    var errors = Validate(dto);
                    if (errors.Count > 0)
                        return System.Threading.Tasks.Task.FromResult(
                            ExcelRowOutcomeResult.Skipped(errors.Joined(), ImportColumnFor.GetValueOrDefault(errors[0].Field)));

                    var line = new SalesOrderLine();
                    Apply(dto, line);
                    _context.SalesOrderLines.Add(line);

                    var day = line.DeliveryDate;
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
                    replaced = await _context.SalesOrderLines
                        .Where(l => l.DeliveryDate >= from && l.DeliveryDate < to)
                        .ExecuteDeleteAsync();
                    _context.ChangeTracker.DetectChanges();
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                },
                _logger);

            if (result.Success && firstDay != null)
            {
                result.Message += $" تم استبدال بنود الفترة من {firstDay:dd/MM/yyyy} إلى {lastDay:dd/MM/yyyy}"
                                  + (replaced > 0 ? $" ({replaced:N0} بند كان مسجلاً سابقاً)." : ".");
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
