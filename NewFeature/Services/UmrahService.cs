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
    public interface IUmrahService
    {
        Task<PagedResultDto<UmrahPilgrimDto>> GetPilgrimsPagedAsync(int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate);
        Task<UmrahPilgrimDto?> GetPilgrimAsync(int id);
        Task<CrudResult<UmrahPilgrimDto>> CreatePilgrimAsync(UmrahPilgrimDto dto);
        Task<CrudResult<UmrahPilgrimDto>> UpdatePilgrimAsync(int id, UmrahPilgrimDto dto);
        Task<bool> DeletePilgrimAsync(int id);
        Task<ExcelImportResultDto> BulkUploadPilgrimsAsync(System.IO.Stream excelStream);

        Task<PagedResultDto<UmrahVoucherDto>> GetVouchersPagedAsync(int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate);
        Task<UmrahVoucherDto?> GetVoucherAsync(int id);
        Task<CrudResult<UmrahVoucherDto>> CreateVoucherAsync(UmrahVoucherDto dto);
        Task<CrudResult<UmrahVoucherDto>> UpdateVoucherAsync(int id, UmrahVoucherDto dto);
        Task<bool> DeleteVoucherAsync(int id);
        Task<ExcelImportResultDto> BulkUploadVouchersAsync(System.IO.Stream excelStream);

        Task<UmrahKpisDto> GetKpisAsync();
    }

    // Umrah department (إدارة العمرة): the Umrah portal's pilgrims and vouchers (Rawahel's two
    // "Umrah" KPI packages). The Umrah pages upload them and list / edit them; the KPIs follow each
    // package's "Dashboard" sheet formula by formula.
    public class UmrahService : IUmrahService
    {
        // The portal's own spellings, as the workbooks' COUNTIFs use them.
        private const string Yes = "نعم";
        private const string StatusExited = "خرج من المملكة";
        private const string StatusInKingdomPrefix = "متواجد داخل المملكة";
        private const string StatusVisaPrinted = "تم طباعة التأشيرة";
        private const string StatusNoVisa = "لم يتم اصدار التأشيره";
        private const string StatusRejectedPart = "مرفوضه";
        private const string StatusAbsentPart = "تغيب";
        private const string StatusExceeded = "تجاوز مدة البرنامج";
        private const string StatusDeathPrefix = "وفاة";
        private const string GenderMale = "ذكر";
        private const string LandArrival = "بري";

        // SQL Server allows ~2,100 parameters per command, so key lists are deleted in chunks.
        private const int DeleteChunk = 500;

        private readonly ApplicationDbContext _context;
        private readonly ILogger<UmrahService> _logger;

        public UmrahService(ApplicationDbContext context, ILogger<UmrahService> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region Pilgrims: index + CRUD
        public async Task<PagedResultDto<UmrahPilgrimDto>> GetPilgrimsPagedAsync(
            int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate)
        {
            (page, pageSize) = Clamp(page, pageSize);
            var query = _context.UmrahPilgrims.AsNoTracking().AsQueryable();
            if (fromDate.HasValue) query = query.Where(p => p.EntryDate >= fromDate.Value.Date);
            if (toDate.HasValue) query = query.Where(p => p.EntryDate < toDate.Value.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p =>
                    p.PilgrimNumber.Contains(term) ||
                    p.GroupNumber.Contains(term) ||
                    (p.GroupName != null && p.GroupName.Contains(term)) ||
                    (p.AgentName != null && p.AgentName.Contains(term)) ||
                    (p.Nationality != null && p.Nationality.Contains(term)) ||
                    (p.Status != null && p.Status.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(p => p.EntryDate).ThenBy(p => p.GroupNumber).ThenBy(p => p.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync();
            return new PagedResultDto<UmrahPilgrimDto> { Items = items.Select(ToDto).ToList(), TotalCount = totalCount, Page = page, PageSize = pageSize };
        }

        public async Task<UmrahPilgrimDto?> GetPilgrimAsync(int id)
        {
            var p = await _context.UmrahPilgrims.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return p == null ? null : ToDto(p);
        }

        public async Task<CrudResult<UmrahPilgrimDto>> CreatePilgrimAsync(UmrahPilgrimDto dto)
        {
            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<UmrahPilgrimDto>.Invalid(errors);
            var p = new UmrahPilgrim();
            Apply(dto, p);
            _context.UmrahPilgrims.Add(p);
            await _context.SaveChangesAsync();
            return CrudResult<UmrahPilgrimDto>.Ok(ToDto(p));
        }

        public async Task<CrudResult<UmrahPilgrimDto>> UpdatePilgrimAsync(int id, UmrahPilgrimDto dto)
        {
            var p = await _context.UmrahPilgrims.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return CrudResult<UmrahPilgrimDto>.Missing();
            var errors = Validate(dto);
            if (errors.Count > 0) return CrudResult<UmrahPilgrimDto>.Invalid(errors);
            Apply(dto, p);
            await _context.SaveChangesAsync();
            return CrudResult<UmrahPilgrimDto>.Ok(ToDto(p));
        }

        public async Task<bool> DeletePilgrimAsync(int id)
        {
            var p = await _context.UmrahPilgrims.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return false;
            _context.UmrahPilgrims.Remove(p);
            await _context.SaveChangesAsync();
            return true;
        }

        private static List<FieldErrorDto> Validate(UmrahPilgrimDto dto)
        {
            var errors = new List<FieldErrorDto>();
            if (string.IsNullOrWhiteSpace(dto.GroupNumber)) errors.Add("groupNumber", "رقم المجموعة مطلوب.");
            if (string.IsNullOrWhiteSpace(dto.PilgrimNumber)) errors.Add("pilgrimNumber", "رقم المعتمر في النظام مطلوب.");
            if (dto.EntryDate.HasValue && dto.ExitDate.HasValue && dto.ExitDate.Value < dto.EntryDate.Value.Date)
                errors.Add("exitDate", "تاريخ الخروج لا يمكن أن يسبق تاريخ الدخول.");
            return errors;
        }

        private static void Apply(UmrahPilgrimDto d, UmrahPilgrim p)
        {
            p.AgentNumber = Clip(d.AgentNumber, 20);
            p.AgentName = Clip(d.AgentName, 120);
            p.SubAgentCode = Clip(d.SubAgentCode, 20);
            p.SubAgentName = Clip(d.SubAgentName, 120);
            p.AgentCountry = Clip(d.AgentCountry, 60);
            p.GroupNumber = Clip(d.GroupNumber, 20) ?? string.Empty;
            p.GroupName = Clip(d.GroupName, 120);
            p.PilgrimNumber = Clip(d.PilgrimNumber, 20) ?? string.Empty;
            p.Nationality = Clip(d.Nationality, 60);
            p.Gender = Clip(d.Gender, 10);
            p.EntryDate = d.EntryDate;
            p.ArrivalFlight = Clip(d.ArrivalFlight, 20);
            p.EntryPort = Clip(d.EntryPort, 80);
            p.ExitDate = d.ExitDate;
            p.DepartureFlight = Clip(d.DepartureFlight, 20);
            p.ExitPort = Clip(d.ExitPort, 80);
            p.StayDays = d.StayDays;
            p.ProgrammeDays = d.ProgrammeDays;
            p.RemainingStayDays = d.RemainingStayDays;
            p.VisaIssueDate = d.VisaIssueDate;
            p.VisaType = Clip(d.VisaType, 30);
            p.Status = Clip(d.Status, 80);
            p.Exited = d.Exited;
            p.IndividualB2C = d.IndividualB2C;
            p.InKingdom = d.InKingdom;
            p.PresencePeriod = Clip(d.PresencePeriod, 80);
            p.VisaExtended = d.VisaExtended;
            p.UmrahPermitIssued = d.UmrahPermitIssued;
            p.RawdahPermitAdded = d.RawdahPermitAdded;
        }

        private static UmrahPilgrimDto ToDto(UmrahPilgrim p) => new()
        {
            Id = p.Id, AgentNumber = p.AgentNumber, AgentName = p.AgentName, SubAgentCode = p.SubAgentCode,
            SubAgentName = p.SubAgentName, AgentCountry = p.AgentCountry, GroupNumber = p.GroupNumber,
            GroupName = p.GroupName, PilgrimNumber = p.PilgrimNumber, Nationality = p.Nationality, Gender = p.Gender,
            EntryDate = p.EntryDate, ArrivalFlight = p.ArrivalFlight, EntryPort = p.EntryPort, ExitDate = p.ExitDate,
            DepartureFlight = p.DepartureFlight, ExitPort = p.ExitPort, StayDays = p.StayDays,
            ProgrammeDays = p.ProgrammeDays, RemainingStayDays = p.RemainingStayDays, VisaIssueDate = p.VisaIssueDate,
            VisaType = p.VisaType, Status = p.Status, Exited = p.Exited, IndividualB2C = p.IndividualB2C,
            InKingdom = p.InKingdom, PresencePeriod = p.PresencePeriod, VisaExtended = p.VisaExtended,
            UmrahPermitIssued = p.UmrahPermitIssued, RawdahPermitAdded = p.RawdahPermitAdded
        };
        #endregion

        #region Vouchers: index + CRUD
        public async Task<PagedResultDto<UmrahVoucherDto>> GetVouchersPagedAsync(
            int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate)
        {
            (page, pageSize) = Clamp(page, pageSize);
            var query = _context.UmrahVouchers.AsNoTracking().AsQueryable();
            if (fromDate.HasValue) query = query.Where(v => v.IssueDate >= fromDate.Value.Date);
            if (toDate.HasValue) query = query.Where(v => v.IssueDate < toDate.Value.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(v =>
                    v.VoucherNumber.Contains(term) ||
                    (v.GroupNumber != null && v.GroupNumber.Contains(term)) ||
                    (v.GroupName != null && v.GroupName.Contains(term)) ||
                    (v.AgentName != null && v.AgentName.Contains(term)) ||
                    (v.SubAgentName != null && v.SubAgentName.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(v => v.IssueDate).ThenBy(v => v.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync();
            return new PagedResultDto<UmrahVoucherDto> { Items = items.Select(ToDto).ToList(), TotalCount = totalCount, Page = page, PageSize = pageSize };
        }

        public async Task<UmrahVoucherDto?> GetVoucherAsync(int id)
        {
            var v = await _context.UmrahVouchers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return v == null ? null : ToDto(v);
        }

        public async Task<CrudResult<UmrahVoucherDto>> CreateVoucherAsync(UmrahVoucherDto dto)
        {
            var errors = Validate(dto);
            var number = dto.VoucherNumber?.Trim() ?? string.Empty;
            if (errors.Count == 0 && await _context.UmrahVouchers.AnyAsync(v => v.VoucherNumber == number))
                errors.Add("voucherNumber", "رقم الفاتورة مسجل مسبقاً.");
            if (errors.Count > 0) return CrudResult<UmrahVoucherDto>.Invalid(errors);
            var v = new UmrahVoucher();
            Apply(dto, v);
            _context.UmrahVouchers.Add(v);
            await _context.SaveChangesAsync();
            return CrudResult<UmrahVoucherDto>.Ok(ToDto(v));
        }

        public async Task<CrudResult<UmrahVoucherDto>> UpdateVoucherAsync(int id, UmrahVoucherDto dto)
        {
            var v = await _context.UmrahVouchers.FirstOrDefaultAsync(x => x.Id == id);
            if (v == null) return CrudResult<UmrahVoucherDto>.Missing();
            var errors = Validate(dto);
            var number = dto.VoucherNumber?.Trim() ?? string.Empty;
            if (errors.Count == 0 && await _context.UmrahVouchers.AnyAsync(x => x.Id != id && x.VoucherNumber == number))
                errors.Add("voucherNumber", "رقم الفاتورة مسجل مسبقاً.");
            if (errors.Count > 0) return CrudResult<UmrahVoucherDto>.Invalid(errors);
            Apply(dto, v);
            await _context.SaveChangesAsync();
            return CrudResult<UmrahVoucherDto>.Ok(ToDto(v));
        }

        public async Task<bool> DeleteVoucherAsync(int id)
        {
            var v = await _context.UmrahVouchers.FirstOrDefaultAsync(x => x.Id == id);
            if (v == null) return false;
            _context.UmrahVouchers.Remove(v);
            await _context.SaveChangesAsync();
            return true;
        }

        private static List<FieldErrorDto> Validate(UmrahVoucherDto dto)
        {
            var errors = new List<FieldErrorDto>();
            if (string.IsNullOrWhiteSpace(dto.VoucherNumber)) errors.Add("voucherNumber", "رقم الفاتورة مطلوب.");
            if (dto.IssueDate == default) errors.Add("issueDate", "تاريخ الإصدار غير مقروء. استخدم الصيغة يوم/شهر/سنة.");
            if (dto.Pilgrims < 0) errors.Add("pilgrims", "عدد المعتمرين لا يمكن أن يكون سالباً.");
            return errors;
        }

        private static void Apply(UmrahVoucherDto d, UmrahVoucher v)
        {
            v.VoucherNumber = Clip(d.VoucherNumber, 20) ?? string.Empty;
            v.AgentName = Clip(d.AgentName, 120);
            v.AgentNumber = Clip(d.AgentNumber, 20);
            v.SubAgentName = Clip(d.SubAgentName, 120);
            v.SubAgentCode = Clip(d.SubAgentCode, 20);
            v.GroupNumber = Clip(d.GroupNumber, 20);
            v.GroupName = Clip(d.GroupName, 120);
            v.Pilgrims = d.Pilgrims;
            v.IssueDate = d.IssueDate;
            v.ExpiryDate = d.ExpiryDate;
            v.Status = Clip(d.Status, 30);
            v.GroundServices = d.GroundServices;
            v.EServices = d.EServices;
            v.VisaFees = d.VisaFees;
            v.Insurance = d.Insurance;
            v.Enrichment = d.Enrichment;
            v.Additional = d.Additional;
            v.Transport = d.Transport;
            v.Hotels = d.Hotels;
            v.MakkahHotels = d.MakkahHotels;
            v.MadinahHotels = d.MadinahHotels;
            v.ProgrammeDays = d.ProgrammeDays;
            v.ReturnedToUmrahCompany = d.ReturnedToUmrahCompany;
            v.TotalAmount = d.TotalAmount;
        }

        private static UmrahVoucherDto ToDto(UmrahVoucher v) => new()
        {
            Id = v.Id, VoucherNumber = v.VoucherNumber, AgentName = v.AgentName, AgentNumber = v.AgentNumber,
            SubAgentName = v.SubAgentName, SubAgentCode = v.SubAgentCode, GroupNumber = v.GroupNumber,
            GroupName = v.GroupName, Pilgrims = v.Pilgrims, IssueDate = v.IssueDate, ExpiryDate = v.ExpiryDate,
            Status = v.Status, GroundServices = v.GroundServices, EServices = v.EServices, VisaFees = v.VisaFees,
            Insurance = v.Insurance, Enrichment = v.Enrichment, Additional = v.Additional, Transport = v.Transport,
            Hotels = v.Hotels, MakkahHotels = v.MakkahHotels, MadinahHotels = v.MadinahHotels,
            ProgrammeDays = v.ProgrammeDays, ReturnedToUmrahCompany = v.ReturnedToUmrahCompany, TotalAmount = v.TotalAmount
        };
        #endregion

        #region KPIs (the two packages' "Dashboard" sheets)
        public async Task<UmrahKpisDto> GetKpisAsync()
        {
            return new UmrahKpisDto
            {
                Pilgrims = await GetPilgrimKpisAsync(),
                Vouchers = await GetVoucherKpisAsync()
            };
        }

        private async Task<UmrahPilgrimKpisDto> GetPilgrimKpisAsync()
        {
            // ~26,000 small rows: one read, then every indicator in memory.
            var rows = await _context.UmrahPilgrims.AsNoTracking()
                .Select(p => new
                {
                    p.AgentNumber, p.GroupNumber, p.Nationality, p.Gender, p.EntryDate, p.ExitDate,
                    p.ArrivalFlight, p.StayDays, p.ProgrammeDays, p.Status, p.Exited, p.InKingdom
                })
                .ToListAsync();

            var dto = new UmrahPilgrimKpisDto();
            if (rows.Count == 0) return dto;

            int total = rows.Count;
            string S(string? s) => s ?? string.Empty;
            dto.HasData = true;
            dto.FirstEntry = rows.Min(r => r.EntryDate);
            dto.LastEntry = rows.Max(r => r.EntryDate);

            dto.Pilgrims = total;
            dto.Entered = rows.Count(r => r.EntryDate.HasValue);
            dto.Exited = rows.Count(r => r.Exited);
            dto.InKingdomNow = rows.Count(r => r.InKingdom);
            dto.ArrivalRatePercent = Share(dto.Entered, total);
            dto.AverageStayDays = Average(rows.Where(r => r.StayDays.HasValue).Select(r => r.StayDays!.Value));

            dto.VisaNotIssued = rows.Count(r => S(r.Status) == StatusNoVisa);
            dto.VisaRejected = rows.Count(r => S(r.Status).Contains(StatusRejectedPart));
            dto.AbsentReported = rows.Count(r => S(r.Status).Contains(StatusAbsentPart));
            dto.ExceededProgramme = rows.Count(r => S(r.Status) == StatusExceeded);
            int females = rows.Count(r => IsFemale(r.Gender));
            dto.FemaleSharePercent = Share(females, total);
            dto.Nationalities = rows.Where(r => r.Nationality != null).Select(r => r.Nationality).Distinct().Count();

            dto.Agents = rows.Where(r => r.AgentNumber != null).Select(r => r.AgentNumber).Distinct().Count();
            dto.Groups = rows.Select(r => r.GroupNumber).Distinct().Count();
            dto.AverageGroupSize = dto.Groups == 0 ? 0 : Math.Round((double)total / dto.Groups, 2, MidpointRounding.AwayFromZero);
            dto.AverageProgrammeDays = Average(rows.Where(r => r.ProgrammeDays.HasValue).Select(r => r.ProgrammeDays!.Value));
            dto.LandArrivals = rows.Count(r => S(r.ArrivalFlight) == LandArrival);
            dto.Deaths = rows.Count(r => S(r.Status).StartsWith(StatusDeathPrefix, StringComparison.Ordinal));

            // Status table: the four big states, everything else as "Other".
            var exitedStatus = rows.Count(r => S(r.Status) == StatusExited);
            var inKingdomStatus = rows.Count(r => S(r.Status).StartsWith(StatusInKingdomPrefix, StringComparison.Ordinal));
            var visaPrinted = rows.Count(r => S(r.Status) == StatusVisaPrinted);
            dto.Statuses = new List<UmrahCountItemDto>
            {
                Item("Exited", exitedStatus, total),
                Item("In Kingdom", inKingdomStatus, total),
                Item("Visa printed", visaPrinted, total),
                Item("No visa", dto.VisaNotIssued, total),
                Item("Other", total - exitedStatus - inKingdomStatus - visaPrinted - dto.VisaNotIssued, total)
            };
            int males = rows.Count(r => S(r.Gender) == GenderMale);
            dto.Genders = new List<UmrahCountItemDto> { Item("Male", males, total), Item("Female", females, total) };

            var topNationalities = rows
                .GroupBy(r => r.Nationality ?? "—")
                .Select(g => (Label: g.Key, Count: g.Count()))
                .OrderByDescending(g => g.Count).Take(5)
                .Select(g => Item(g.Label, g.Count, total))
                .ToList();
            topNationalities.Add(Item("Other", total - topNationalities.Sum(n => n.Count), total));
            dto.TopNationalities = topNationalities;

            // Entries by entry month, exits by exit month.
            var entries = rows.Where(r => r.EntryDate.HasValue)
                .GroupBy(r => (r.EntryDate!.Value.Year, r.EntryDate!.Value.Month))
                .ToDictionary(g => g.Key, g => g.Count());
            var exits = rows.Where(r => r.ExitDate.HasValue)
                .GroupBy(r => (r.ExitDate!.Value.Year, r.ExitDate!.Value.Month))
                .ToDictionary(g => g.Key, g => g.Count());
            dto.Months = entries.Keys.Union(exits.Keys)
                .OrderBy(k => k.Year).ThenBy(k => k.Month)
                .Select(k => new UmrahPilgrimMonthDto
                {
                    Year = k.Year,
                    Month = k.Month,
                    Entries = entries.GetValueOrDefault(k),
                    Exits = exits.GetValueOrDefault(k)
                })
                .ToList();

            return dto;
        }

        private async Task<UmrahVoucherKpisDto> GetVoucherKpisAsync()
        {
            var rows = await _context.UmrahVouchers.AsNoTracking().ToListAsync();
            var dto = new UmrahVoucherKpisDto();
            if (rows.Count == 0) return dto;

            dto.HasData = true;
            dto.FirstIssue = rows.Min(v => v.IssueDate);
            dto.LastIssue = rows.Max(v => v.IssueDate);

            dto.TotalAmount = rows.Sum(v => v.TotalAmount);
            dto.Vouchers = rows.Count;
            dto.Pilgrims = rows.Sum(v => v.Pilgrims);
            dto.AmountPerPilgrim = dto.Pilgrims == 0 ? 0m : dto.TotalAmount / dto.Pilgrims;
            dto.AverageGroupSize = Math.Round((double)dto.Pilgrims / dto.Vouchers, 2, MidpointRounding.AwayFromZero);
            dto.AverageProgrammeDays = Average(rows.Where(v => v.ProgrammeDays.HasValue).Select(v => v.ProgrammeDays!.Value));

            dto.VisaFees = rows.Sum(v => v.VisaFees);
            dto.Hotels = rows.Sum(v => v.Hotels);
            dto.Transport = rows.Sum(v => v.Transport);
            dto.ReturnedToUmrahCompany = rows.Sum(v => v.ReturnedToUmrahCompany);
            dto.ReturnMarginPercent = Share(dto.ReturnedToUmrahCompany, dto.TotalAmount);
            dto.Agents = rows.Where(v => v.AgentName != null).Select(v => v.AgentName).Distinct().Count();

            dto.Insurance = rows.Sum(v => v.Insurance);
            dto.EServices = rows.Sum(v => v.EServices);
            dto.GroundServices = rows.Sum(v => v.GroundServices);
            dto.MakkahHotels = rows.Sum(v => v.MakkahHotels);
            dto.MadinahHotels = rows.Sum(v => v.MadinahHotels);
            dto.SubAgents = rows.Where(v => v.SubAgentName != null).Select(v => v.SubAgentName).Distinct().Count();

            // Component table, in the workbook's order; "Other" is the total less those six, as the
            // workbook computes it (negative here because the returned amount is part of the total).
            var components = new List<(string Label, decimal Amount)>
            {
                ("Visa fees", dto.VisaFees), ("Hotels", dto.Hotels), ("Returned", dto.ReturnedToUmrahCompany),
                ("E-services", dto.EServices), ("Transport", dto.Transport), ("Insurance", dto.Insurance)
            };
            components.Add(("Other", dto.TotalAmount - components.Sum(c => c.Amount)));
            dto.Components = components.Select(c => AmountItem(c.Label, c.Amount, dto.TotalAmount)).ToList();

            var topAgents = rows
                .GroupBy(v => v.AgentName ?? "—")
                .Select(g => (Label: g.Key, Amount: g.Sum(v => v.TotalAmount)))
                .OrderByDescending(g => g.Amount).Take(5)
                .Select(g => AmountItem(g.Label, g.Amount, dto.TotalAmount))
                .ToList();
            topAgents.Add(AmountItem("Other", dto.TotalAmount - topAgents.Sum(a => a.Amount), dto.TotalAmount));
            dto.TopAgents = topAgents;

            dto.Months = rows
                .GroupBy(v => (v.IssueDate.Year, v.IssueDate.Month))
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new UmrahVoucherMonthDto
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Amount = g.Sum(v => v.TotalAmount),
                    Pilgrims = g.Sum(v => v.Pilgrims),
                    Vouchers = g.Count()
                })
                .ToList();

            return dto;
        }

        // The portal writes "أنثي"; accept the standard spelling "أنثى" too.
        private static bool IsFemale(string? gender) => gender == "أنثي" || gender == "أنثى";

        private static UmrahCountItemDto Item(string label, int count, int total) =>
            new() { Label = label, Count = count, SharePercent = Share(count, total) };

        private static UmrahAmountItemDto AmountItem(string label, decimal amount, decimal total) =>
            new() { Label = label, Amount = amount, SharePercent = Share(amount, total) };

        private static double Average(IEnumerable<int> values)
        {
            var list = values.ToList();
            return list.Count == 0 ? 0 : Math.Round(list.Average(), 2, MidpointRounding.AwayFromZero);
        }

        private static double Share(int part, int whole) =>
            whole == 0 ? 0 : Math.Round((double)part / whole * 100, 1, MidpointRounding.AwayFromZero);

        private static double Share(decimal part, decimal whole) =>
            whole == 0 ? 0 : Math.Round((double)(part / whole) * 100, 1, MidpointRounding.AwayFromZero);
        #endregion

        #region Bulk uploads
        // The pilgrims export is a snapshot per group: an upload deletes every stored pilgrim of the
        // groups in the file and inserts the file's pilgrims, in one transaction. Re-uploading never
        // duplicates anyone, and a later export of the same groups refreshes their statuses.
        public async Task<ExcelImportResultDto> BulkUploadPilgrimsAsync(System.IO.Stream excelStream)
        {
            var groups = new HashSet<string>(StringComparer.Ordinal);
            int replaced = 0;
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            _context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.UmrahPilgrims,
                row =>
                {
                    var dto = new UmrahPilgrimDto
                    {
                        AgentNumber = Blank(row.GetString(DepartmentTemplates.PilAgentNumber)),
                        AgentName = Blank(row.GetString(DepartmentTemplates.PilAgentName)),
                        SubAgentCode = Blank(row.GetString(DepartmentTemplates.PilSubAgentCode)),
                        SubAgentName = Blank(row.GetString(DepartmentTemplates.PilSubAgentName)),
                        AgentCountry = Blank(row.GetString(DepartmentTemplates.PilAgentCountry)),
                        GroupNumber = row.GetString(DepartmentTemplates.PilGroupNumber),
                        GroupName = Blank(row.GetString(DepartmentTemplates.PilGroupName)),
                        PilgrimNumber = row.GetString(DepartmentTemplates.PilPilgrimNumber),
                        Nationality = Blank(row.GetString(DepartmentTemplates.PilNationality)),
                        Gender = Blank(row.GetString(DepartmentTemplates.PilGender)),
                        EntryDate = row.GetDate(DepartmentTemplates.PilEntryDate),
                        ArrivalFlight = Blank(row.GetString(DepartmentTemplates.PilArrivalFlight)),
                        EntryPort = Blank(row.GetString(DepartmentTemplates.PilEntryPort)),
                        ExitDate = row.GetDate(DepartmentTemplates.PilExitDate),
                        DepartureFlight = Blank(row.GetString(DepartmentTemplates.PilDepartureFlight)),
                        ExitPort = Blank(row.GetString(DepartmentTemplates.PilExitPort)),
                        StayDays = row.GetInt(DepartmentTemplates.PilStayDays),
                        ProgrammeDays = row.GetInt(DepartmentTemplates.PilProgrammeDays),
                        RemainingStayDays = row.GetInt(DepartmentTemplates.PilRemainingStayDays),
                        VisaIssueDate = row.GetDate(DepartmentTemplates.PilVisaIssueDate),
                        VisaType = Blank(row.GetString(DepartmentTemplates.PilVisaType)),
                        Status = Blank(row.GetString(DepartmentTemplates.PilStatus)),
                        Exited = row.GetString(DepartmentTemplates.PilExited) == Yes,
                        IndividualB2C = row.GetString(DepartmentTemplates.PilB2C) == Yes,
                        InKingdom = row.GetString(DepartmentTemplates.PilInKingdom) == Yes,
                        PresencePeriod = Blank(row.GetString(DepartmentTemplates.PilPresencePeriod)),
                        VisaExtended = row.GetString(DepartmentTemplates.PilVisaExtended) == Yes,
                        UmrahPermitIssued = row.GetString(DepartmentTemplates.PilUmrahPermit) == Yes,
                        RawdahPermitAdded = row.GetString(DepartmentTemplates.PilRawdahPermit) == Yes
                    };

                    var errors = Validate(dto);
                    if (errors.Count > 0)
                        return System.Threading.Tasks.Task.FromResult(ExcelRowOutcomeResult.Skipped(errors.Joined()));

                    var p = new UmrahPilgrim();
                    Apply(dto, p);
                    _context.UmrahPilgrims.Add(p);
                    groups.Add(p.GroupNumber);
                    return System.Threading.Tasks.Task.FromResult(ExcelRowOutcomeResult.Inserted());
                },
                async () =>
                {
                    if (groups.Count == 0) return;
                    await using var tx = await _context.Database.BeginTransactionAsync();
                    foreach (var chunk in groups.Chunk(DeleteChunk))
                    {
                        replaced += await _context.UmrahPilgrims
                            .Where(p => chunk.Contains(p.GroupNumber))
                            .ExecuteDeleteAsync();
                    }
                    _context.ChangeTracker.DetectChanges();
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                },
                _logger);

            if (result.Success && groups.Count > 0)
            {
                result.Message += $" تم تحديث {groups.Count:N0} مجموعة"
                                  + (replaced > 0 ? $" ({replaced:N0} معتمر كان مسجلاً سابقاً فيها)." : ".");
            }
            return result;
        }

        // Voucher numbers are unique: an upload replaces the vouchers it contains.
        public async Task<ExcelImportResultDto> BulkUploadVouchersAsync(System.IO.Stream excelStream)
        {
            var numbers = new HashSet<string>(StringComparer.Ordinal);
            int replaced = 0;
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            _context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.UmrahVouchers,
                row =>
                {
                    var dto = new UmrahVoucherDto
                    {
                        VoucherNumber = row.GetString(DepartmentTemplates.VouNumber),
                        AgentName = Blank(row.GetString(DepartmentTemplates.VouAgentName)),
                        AgentNumber = Blank(row.GetString(DepartmentTemplates.VouAgentNumber)),
                        SubAgentName = Blank(row.GetString(DepartmentTemplates.VouSubAgentName)),
                        SubAgentCode = Blank(row.GetString(DepartmentTemplates.VouSubAgentCode)),
                        GroupNumber = Blank(row.GetString(DepartmentTemplates.VouGroupNumber)),
                        GroupName = Blank(row.GetString(DepartmentTemplates.VouGroupName)),
                        Pilgrims = row.GetInt(DepartmentTemplates.VouPilgrims) ?? 0,
                        IssueDate = row.GetDate(DepartmentTemplates.VouIssueDate) ?? default,
                        ExpiryDate = row.GetDate(DepartmentTemplates.VouExpiryDate),
                        Status = Blank(row.GetString(DepartmentTemplates.VouStatus)),
                        GroundServices = row.GetDecimal(DepartmentTemplates.VouGroundServices) ?? 0m,
                        EServices = row.GetDecimal(DepartmentTemplates.VouEServices) ?? 0m,
                        VisaFees = row.GetDecimal(DepartmentTemplates.VouVisaFees) ?? 0m,
                        Insurance = row.GetDecimal(DepartmentTemplates.VouInsurance) ?? 0m,
                        Enrichment = row.GetDecimal(DepartmentTemplates.VouEnrichment) ?? 0m,
                        Additional = row.GetDecimal(DepartmentTemplates.VouAdditional) ?? 0m,
                        Transport = row.GetDecimal(DepartmentTemplates.VouTransport) ?? 0m,
                        Hotels = row.GetDecimal(DepartmentTemplates.VouHotels) ?? 0m,
                        MakkahHotels = row.GetDecimal(DepartmentTemplates.VouMakkahHotels) ?? 0m,
                        MadinahHotels = row.GetDecimal(DepartmentTemplates.VouMadinahHotels) ?? 0m,
                        ProgrammeDays = row.GetInt(DepartmentTemplates.VouProgrammeDays),
                        ReturnedToUmrahCompany = row.GetDecimal(DepartmentTemplates.VouReturned) ?? 0m,
                        TotalAmount = row.GetDecimal(DepartmentTemplates.VouTotal) ?? 0m
                    };

                    var errors = Validate(dto);
                    if (errors.Count == 0 && !numbers.Add(dto.VoucherNumber.Trim()))
                        errors.Add("voucherNumber", "رقم الفاتورة مكرر داخل الملف.");
                    if (errors.Count > 0)
                        return System.Threading.Tasks.Task.FromResult(ExcelRowOutcomeResult.Skipped(errors.Joined()));

                    var v = new UmrahVoucher();
                    Apply(dto, v);
                    _context.UmrahVouchers.Add(v);
                    return System.Threading.Tasks.Task.FromResult(ExcelRowOutcomeResult.Inserted());
                },
                async () =>
                {
                    if (numbers.Count == 0) return;
                    await using var tx = await _context.Database.BeginTransactionAsync();
                    foreach (var chunk in numbers.Chunk(DeleteChunk))
                    {
                        replaced += await _context.UmrahVouchers
                            .Where(v => chunk.Contains(v.VoucherNumber))
                            .ExecuteDeleteAsync();
                    }
                    _context.ChangeTracker.DetectChanges();
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                },
                _logger);

            if (result.Success && replaced > 0)
                result.Message += $" تم استبدال {replaced:N0} فاتورة كانت مسجلة سابقاً.";
            return result;
        }
        #endregion

        private static (int Page, int PageSize) Clamp(int page, int pageSize) =>
            (page < 1 ? 1 : page, pageSize < 1 ? 20 : Math.Min(pageSize, 200));

        private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

        private static string? Clip(string? value, int maxLength)
        {
            var trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length == 0) return null;
            return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
        }
    }
}
