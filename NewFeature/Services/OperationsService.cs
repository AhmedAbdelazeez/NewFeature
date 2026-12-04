using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewFeature.Services.ExcelImport;
using NewFeature.Models;
using NewFeature.Services.Repositories;

namespace NewFeature.Services
{
    public class OperationsService : IOperationsService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<OperationsService> _logger;

        public OperationsService(ApplicationDbContext context, ILogger<OperationsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region KPIs Calculation
        // The eighteen indicators of Rawahel's "Operations: trips" KPI workbook (08_Operations_Trips),
        // each computed the way that workbook's Dashboard sheet computes it, so the dashboard shows
        // the same figures the department sees in its own file.
        public async Task<OperationsKpisDto> GetOperationsKpisAsync()
        {
            // Only the columns the indicators read: the table holds hundreds of thousands of trips.
            var rows = await _context.OperationsDispatchRecords.AsNoTracking()
                .Select(r => new
                {
                    r.DeliveryDate,
                    r.Completion,
                    r.CustomerAccount,
                    r.CustomerName,
                    r.BusNumber,
                    r.DriverNumber,
                    r.AdditionalDriverNumber,
                    r.Direction,
                    r.DirectionName,
                    r.PlannedKm,
                    r.DieselLiters,
                    r.Amount
                })
                .ToListAsync();

            var dto = new OperationsKpisDto();
            int trips = rows.Count;
            if (trips == 0) return dto;

            dto.HasData = true;
            var first = rows.Min(r => r.DeliveryDate).Date;
            var latest = rows.Max(r => r.DeliveryDate).Date;
            dto.PeriodStart = first;
            dto.PeriodEnd = latest;
            dto.CurrentYear = latest.Year;

            double Pct(double part, double whole) => whole > 0 ? Math.Round(part / whole * 100.0, 2) : 0;

            // Status, exactly as the workbook counts it: "Completed", "Canceled*", "Started".
            int completed = rows.Count(r => IsStatus(r.Completion, "Completed"));
            int cancelled = rows.Count(r => (r.Completion ?? "").Trim().StartsWith("Canceled", StringComparison.OrdinalIgnoreCase));
            int started = rows.Count(r => IsStatus(r.Completion, "Started"));

            dto.TotalDispatchOrders = trips;
            dto.CompletedOrdersCount = completed;
            dto.CompletionRatePercent = Pct(completed, trips);
            dto.CancelledCount = cancelled;
            dto.CancellationRatePercent = Pct(cancelled, trips);
            dto.StartedNotClosedCount = started;

            // Trips per calendar day of the period the data covers (01/01/2025 - 30/11/2026 = 699).
            int calendarDays = (latest - first).Days + 1;
            dto.TripsPerDay = Math.Round((double)trips / calendarDays, 1);

            // This year to date against the same months of last year: the workbook's
            // "TRIPS 2026 VS JAN-NOV 2025" with the year and the cut-off month taken from the data.
            int year = latest.Year;
            var prevYearStart = new DateTime(year - 1, 1, 1);
            var prevYearCutoff = new DateTime(year - 1, latest.Month, 1).AddMonths(1);
            dto.TripsCurrentYear = rows.Count(r => r.DeliveryDate.Year == year);
            dto.TripsPreviousYear = rows.Count(r => r.DeliveryDate.Year == year - 1);
            dto.TripsPreviousYearSamePeriod = rows.Count(r => r.DeliveryDate >= prevYearStart && r.DeliveryDate < prevYearCutoff);
            dto.TripsGrowthPercent = dto.TripsPreviousYearSamePeriod > 0
                ? Math.Round(((double)dto.TripsCurrentYear / dto.TripsPreviousYearSamePeriod - 1) * 100.0, 2)
                : null;

            double diesel = rows.Sum(r => r.DieselLiters ?? 0);
            double plannedKm = rows.Sum(r => r.PlannedKm ?? 0);
            dto.TotalDieselLiters = diesel;
            dto.TotalPlannedKm = plannedKm;
            dto.DieselPer100PlannedKm = plannedKm > 0 ? Math.Round(diesel / plannedKm * 100.0, 1) : 0;
            dto.DieselPerTrip = Math.Round(diesel / trips, 1);

            dto.ClientsServedCount = DistinctCount(rows.Select(r => r.CustomerAccount));
            dto.BusesDeployedCount = DistinctCount(rows.Select(r => r.BusNumber));
            dto.DriversAssignedCount = DistinctCount(rows.Select(r => r.DriverNumber).Concat(rows.Select(r => r.AdditionalDriverNumber)));
            dto.RoutesCount = DistinctCount(rows.Select(r => r.Direction));
            dto.TwoDriverTripsCount = rows.Count(r => !string.IsNullOrWhiteSpace(r.AdditionalDriverNumber));
            dto.TripAmountCurrentYear = Math.Round(rows.Where(r => r.DeliveryDate.Year == year).Sum(r => r.Amount ?? 0), 2);

            // Details: trip status, top five customers, trips by month, top ten routes.
            dto.StatusBreakdown = new List<OperationsCountItemDto>
            {
                new() { Label = "Completed", Count = completed, SharePercentage = Pct(completed, trips) },
                new() { Label = "Canceled", Count = cancelled, SharePercentage = Pct(cancelled, trips) },
                new() { Label = "Started", Count = started, SharePercentage = Pct(started, trips) },
                new() { Label = "Other", Count = trips - completed - cancelled - started, SharePercentage = Pct(trips - completed - cancelled - started, trips) }
            };

            var topCustomers = rows
                .Where(r => !string.IsNullOrWhiteSpace(r.CustomerName))
                .GroupBy(r => r.CustomerName.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => new OperationsCountItemDto { Label = g.Key, Count = g.Count(), SharePercentage = Pct(g.Count(), trips) })
                .OrderByDescending(c => c.Count)
                .Take(5)
                .ToList();
            int otherCustomers = trips - topCustomers.Sum(c => c.Count);
            topCustomers.Add(new OperationsCountItemDto { Label = "Other", Count = otherCustomers, SharePercentage = Pct(otherCustomers, trips) });
            dto.TopCustomers = topCustomers;

            dto.Monthly = rows
                .GroupBy(r => new DateTime(r.DeliveryDate.Year, r.DeliveryDate.Month, 1))
                .OrderBy(g => g.Key)
                .Select(g => new OperationsMonthDto
                {
                    Month = g.Key,
                    Trips = g.Count(),
                    Completed = g.Count(r => IsStatus(r.Completion, "Completed")),
                    DieselLiters = g.Sum(r => r.DieselLiters ?? 0),
                    PlannedKm = g.Sum(r => r.PlannedKm ?? 0)
                })
                .ToList();

            dto.TopDirections = rows
                .Where(r => !string.IsNullOrWhiteSpace(r.DirectionName))
                .GroupBy(r => r.DirectionName!.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => new OperationsDirectionUsageDto
                {
                    Direction = g.Select(x => x.Direction).FirstOrDefault(d => !string.IsNullOrWhiteSpace(d)) ?? string.Empty,
                    DirectionName = g.Key,
                    OrdersCount = g.Count(),
                    SharePercentage = Pct(g.Count(), trips)
                })
                .OrderByDescending(d => d.OrdersCount)
                .Take(10)
                .ToList();

            return dto;
        }

        private static bool IsStatus(string? value, string status) =>
            string.Equals((value ?? "").Trim(), status, StringComparison.OrdinalIgnoreCase);

        private static int DistinctCount(IEnumerable<string?> values) =>
            values.Where(v => !string.IsNullOrWhiteSpace(v))
                  .Select(v => v!.Trim())
                  .Distinct(StringComparer.OrdinalIgnoreCase)
                  .Count();

        #endregion

        #region Dispatch records: index + CRUD
        public async Task<PagedResultDto<OperationsDispatchRecordDto>> GetDispatchRecordsPagedAsync(
            int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var query = _context.OperationsDispatchRecords.AsNoTracking().AsQueryable();
            if (fromDate.HasValue) query = query.Where(r => r.DeliveryDate >= fromDate.Value.Date);
            if (toDate.HasValue) query = query.Where(r => r.DeliveryDate < toDate.Value.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(r =>
                    r.RentOrder.Contains(term) ||
                    r.CustomerName.Contains(term) ||
                    r.BusNumber.Contains(term) ||
                    r.DriverName.Contains(term) ||
                    r.Direction.Contains(term) ||
                    (r.DirectionName != null && r.DirectionName.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(r => r.DeliveryDate).ThenBy(r => r.RentOrder).ThenBy(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResultDto<OperationsDispatchRecordDto>
            {
                Items = items.Select(ToDto).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<OperationsDispatchRecordDto?> GetDispatchRecordAsync(int id)
        {
            var record = await _context.OperationsDispatchRecords.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            return record == null ? null : ToDto(record);
        }

        public async Task<CrudResult<OperationsDispatchRecordDto>> CreateDispatchRecordAsync(OperationsDispatchRecordDto dto)
        {
            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<OperationsDispatchRecordDto>.Invalid(errors);

            var record = new OperationsDispatchRecord();
            Apply(dto, record);
            _context.OperationsDispatchRecords.Add(record);
            await _context.SaveChangesAsync();
            return CrudResult<OperationsDispatchRecordDto>.Ok(ToDto(record));
        }

        public async Task<CrudResult<OperationsDispatchRecordDto>> UpdateDispatchRecordAsync(int id, OperationsDispatchRecordDto dto)
        {
            var record = await _context.OperationsDispatchRecords.FirstOrDefaultAsync(r => r.Id == id);
            if (record == null) return CrudResult<OperationsDispatchRecordDto>.Missing();

            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<OperationsDispatchRecordDto>.Invalid(errors);

            Apply(dto, record);
            await _context.SaveChangesAsync();
            return CrudResult<OperationsDispatchRecordDto>.Ok(ToDto(record));
        }

        public async Task<bool> DeleteDispatchRecordAsync(int id)
        {
            var record = await _context.OperationsDispatchRecords.FirstOrDefaultAsync(r => r.Id == id);
            if (record == null) return false;
            _context.OperationsDispatchRecords.Remove(record);
            await _context.SaveChangesAsync();
            return true;
        }

        // The single rule set for a dispatch line. The Excel import runs every row through it and
        // the page's add/edit form does the same, so both entry paths accept exactly the same data.
        // Field names are the DTO's camelCase property names, which is what the page's form uses.
        // Only what makes a row a trip at all is mandatory: AX exports real trips with no customer
        // name, no driver name or no direction code, and Rawahel counts every one of them.
        private static List<FieldErrorDto> Validate(OperationsDispatchRecordDto dto)
        {
            var errors = new List<FieldErrorDto>();

            if (string.IsNullOrWhiteSpace(dto.RentOrder)) errors.Add("rentOrder", "أمر الإيجار (Rent Order) مطلوب.");
            if (string.IsNullOrWhiteSpace(dto.BusNumber)) errors.Add("busNumber", "رقم الحافلة مطلوب.");
            if (dto.DeliveryDate == default)
                errors.Add("deliveryDate", "تاريخ التنفيذ (DELV. Date) غير مقروء. استخدم الصيغة يوم/شهر/سنة.");
            if (string.IsNullOrWhiteSpace(dto.Completion)) errors.Add("completion", "حالة التنفيذ (Completion) مطلوبة.");

            if (dto.PlannedKm is < 0) errors.Add("plannedKm", "الكيلومترات المخططة لا يمكن أن تكون بالسالب.");
            if (dto.DieselLiters is < 0) errors.Add("dieselLiters", "الديزل لا يمكن أن يكون بالسالب.");

            return errors;
        }

        private static void Apply(OperationsDispatchRecordDto dto, OperationsDispatchRecord record)
        {
            record.Direction = Truncate(dto.Direction, 50);
            record.DirectionName = TruncateOrNull(dto.DirectionName, 200);
            record.RentOrder = Truncate(dto.RentOrder, 50);
            record.CustomerAccount = TruncateOrNull(dto.CustomerAccount, 50);
            record.CustomerName = Truncate(dto.CustomerName, 250);
            record.BusType = TruncateOrNull(dto.BusType, 100);
            record.BusNumber = Truncate(dto.BusNumber, 50);
            record.DeliveryDate = dto.DeliveryDate.Date;
            record.PlannedStart = dto.PlannedStart;
            record.PlannedEnd = dto.PlannedEnd;
            record.DriverNumber = TruncateOrNull(dto.DriverNumber, 50);
            record.DriverName = Truncate(dto.DriverName, 250);
            record.AdditionalDriverNumber = TruncateOrNull(dto.AdditionalDriverNumber, 50);
            record.AdditionalDriverName = TruncateOrNull(dto.AdditionalDriverName, 250);
            record.Location = TruncateOrNull(dto.Location, 200);
            record.FromLocation = TruncateOrNull(dto.FromLocation, 200);
            record.ToLocation = TruncateOrNull(dto.ToLocation, 200);
            record.ActualKm = dto.ActualKm;
            record.PlannedKm = dto.PlannedKm;
            record.DieselLiters = dto.DieselLiters;
            record.Amount = dto.Amount;
            record.Completion = Truncate(dto.Completion, 50);
            record.IsCompleted = IsCompletedStatus(dto.Completion);
        }

        private static OperationsDispatchRecordDto ToDto(OperationsDispatchRecord r) => new()
        {
            Id = r.Id,
            Direction = r.Direction,
            DirectionName = r.DirectionName,
            RentOrder = r.RentOrder,
            CustomerAccount = r.CustomerAccount,
            CustomerName = r.CustomerName,
            BusType = r.BusType,
            BusNumber = r.BusNumber,
            DeliveryDate = r.DeliveryDate,
            PlannedStart = r.PlannedStart,
            PlannedEnd = r.PlannedEnd,
            DriverNumber = r.DriverNumber,
            DriverName = r.DriverName,
            AdditionalDriverNumber = r.AdditionalDriverNumber,
            AdditionalDriverName = r.AdditionalDriverName,
            Location = r.Location,
            FromLocation = r.FromLocation,
            ToLocation = r.ToLocation,
            ActualKm = r.ActualKm,
            PlannedKm = r.PlannedKm,
            DieselLiters = r.DieselLiters,
            Amount = r.Amount,
            Completion = r.Completion
        };
        #endregion

        #region Bulk Upload (AX Operation Report)
        // Excel column each DTO field is reported against when an import row is rejected.
        private static readonly Dictionary<string, string> ImportColumnFor = new()
        {
            ["rentOrder"] = "Rent Order", ["busNumber"] = "Bus number", ["deliveryDate"] = "DELV. Date",
            ["completion"] = "Completion", ["plannedKm"] = "PlannedKM", ["dieselLiters"] = "Diesel"
        };

        // Every row of the file is a trip, and AX repeats the same rental order + bus + direction on
        // one day, so rows cannot be matched one by one. Instead an upload replaces the period it
        // covers: every stored trip from the file's first date to its last is deleted and the file's
        // rows take their place, in one transaction. Re-uploading a month (or the full KPI package)
        // therefore never duplicates anything.
        public async Task<ExcelImportResultDto> BulkUploadDispatchLogAsync(System.IO.Stream excelStream)
        {
            DateTime? firstDay = null, lastDay = null;
            int replaced = 0;

            // A full KPI package is ~276,000 trips: change detection on every Add would dominate.
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            _context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.Operations,
                row =>
                {
                    var dto = new OperationsDispatchRecordDto
                    {
                        Direction = row.GetString(DepartmentTemplates.OperationsDirection),
                        DirectionName = row.GetString(DepartmentTemplates.OperationsDirectionName),
                        RentOrder = row.GetString(DepartmentTemplates.OperationsRentOrder),
                        CustomerAccount = row.GetString(DepartmentTemplates.OperationsCustomerAccount),
                        CustomerName = row.GetString(DepartmentTemplates.OperationsCustomerName),
                        BusType = row.GetString(DepartmentTemplates.OperationsBusType),
                        BusNumber = row.GetString(DepartmentTemplates.OperationsBusNumber),
                        DeliveryDate = row.GetDate(DepartmentTemplates.OperationsDeliveryDate)?.Date ?? default,
                        PlannedStart = row.GetDate(DepartmentTemplates.OperationsPlannedStart),
                        PlannedEnd = row.GetDate(DepartmentTemplates.OperationsPlannedEnd),
                        DriverNumber = row.GetString(DepartmentTemplates.OperationsDriverNo),
                        DriverName = row.GetString(DepartmentTemplates.OperationsDriverName),
                        AdditionalDriverNumber = row.GetString(DepartmentTemplates.OperationsAddDriverNo),
                        AdditionalDriverName = row.GetString(DepartmentTemplates.OperationsAddDriverName),
                        Location = row.GetString(DepartmentTemplates.OperationsLocation),
                        FromLocation = row.GetString(DepartmentTemplates.OperationsFromLocation),
                        ToLocation = row.GetString(DepartmentTemplates.OperationsToLocation),
                        ActualKm = (double?)row.GetDecimal(DepartmentTemplates.OperationsActualKm),
                        PlannedKm = (double?)row.GetDecimal(DepartmentTemplates.OperationsPlannedKm),
                        DieselLiters = (double?)row.GetDecimal(DepartmentTemplates.OperationsDiesel),
                        Amount = row.GetDecimal(DepartmentTemplates.OperationsAmount),
                        Completion = row.GetString(DepartmentTemplates.OperationsCompletion)
                    };

                    var errors = Validate(dto);
                    if (errors.Count > 0)
                        return System.Threading.Tasks.Task.FromResult(
                            ExcelRowOutcomeResult.Skipped(errors.Joined(), ImportColumnFor.GetValueOrDefault(errors[0].Field)));

                    var record = new OperationsDispatchRecord();
                    Apply(dto, record);
                    _context.OperationsDispatchRecords.Add(record);

                    var day = record.DeliveryDate;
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
                    replaced = await _context.OperationsDispatchRecords
                        .Where(r => r.DeliveryDate >= from && r.DeliveryDate < to)
                        .ExecuteDeleteAsync();
                    _context.ChangeTracker.DetectChanges();
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                },
                _logger);

            if (result.Success && firstDay != null)
            {
                result.Message += $" تم استبدال رحلات الفترة من {firstDay:dd/MM/yyyy} إلى {lastDay:dd/MM/yyyy}"
                                  + (replaced > 0 ? $" ({replaced:N0} رحلة كانت مسجلة سابقاً)." : ".");
            }

            return result;
        }

        // The Completion column is free text in practice ("Completed", "مكتمل", "Canceled"), so it
        // is stored verbatim and only the completed/not-completed decision is normalised here.
        private static bool IsCompletedStatus(string raw)
        {
            var value = (raw ?? "").Trim();
            if (value.IndexOf("complete", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (value.IndexOf("closed", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (value.IndexOf("done", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (value.Contains("مكتمل") || value.Contains("منفذ") || value.Contains("تم")) return true;
            return false;
        }

        private static string Truncate(string? value, int maxLength)
        {
            var trimmed = (value ?? string.Empty).Trim();
            return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
        }

        private static string? TruncateOrNull(string? value, int maxLength) =>
            string.IsNullOrWhiteSpace(value) ? null : Truncate(value, maxLength);
        #endregion
    }
}
