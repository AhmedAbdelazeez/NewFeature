using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NewFeature.Models;
using Microsoft.Extensions.Logging;
using NewFeature.Services.ExcelImport;
using NewFeature.Services.Repositories;

namespace NewFeature.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeService> _logger;

        public EmployeeService(ApplicationDbContext context, ILogger<EmployeeService> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region Employee CRUD
        public async Task<IEnumerable<EmployeeDto>> GetAllEmployeesAsync()
        {
            var employees = await _context.Employees
                .Include(e => e.Department)
                .Include(e => e.User)
                .ThenInclude(u => u != null ? u.AssignedTasks : null)
                .ToListAsync();

            return employees.Select(e => MapToEmployeeDto(e));
        }

        // Backs the Employees management page's roster table. Materializes once via the existing
        // EF query, then filters/orders/pages in memory - matching the house style used by
        // FleetService.GetVehiclesPagedAsync elsewhere in this codebase.
        public async Task<PagedResultDto<EmployeeDto>> GetEmployeesPagedAsync(int page, int pageSize, string? search)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var employees = await _context.Employees
                .Include(e => e.Department)
                .Include(e => e.User)
                .ThenInclude(u => u != null ? u.AssignedTasks : null)
                .ToListAsync();

            var dtos = employees.Select(e => MapToEmployeeDto(e)).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                dtos = dtos.Where(e =>
                    Contains(e.EmployeeCode, term) ||
                    Contains(e.FullNameEn, term) ||
                    Contains(e.FullNameAr, term) ||
                    Contains(e.Nationality, term) ||
                    Contains(e.EmployeeGroup, term) ||
                    Contains(e.PhoneNumber, term) ||
                    Contains(e.Role, term) ||
                    Contains(e.DepartmentNameEn, term) ||
                    Contains(e.DepartmentNameAr, term));
            }

            var ordered = dtos.OrderByDescending(e => e.Id).ToList();
            var totalCount = ordered.Count;

            var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return new PagedResultDto<EmployeeDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<EmployeeDto?> GetEmployeeByIdAsync(int id)
        {
            var employee = await _context.Employees
                .Include(e => e.Department)
                .Include(e => e.User)
                .ThenInclude(u => u != null ? u.AssignedTasks : null)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null) return null;
            return MapToEmployeeDto(employee);
        }

        public async Task<EmployeeDto> CreateEmployeeAsync(EmployeeDto dto)
        {
            var employee = new Employee
            {
                FullNameEn = dto.FullNameEn,
                FullNameAr = dto.FullNameAr,
                PhoneNumber = dto.PhoneNumber,
                Role = dto.Role,
                DepartmentId = dto.DepartmentId,
                JoinDate = dto.JoinDate,
                Salary = dto.Salary,
                Rating = dto.Rating,
                EmployeeCode = NullIfBlank(dto.EmployeeCode?.Trim()),
                BirthDate = dto.BirthDate,
                EmployeeGroup = NullIfBlank(dto.EmployeeGroup?.Trim()),
                Nationality = NullIfBlank(dto.Nationality?.Trim()),
                Qualification = NullIfBlank(dto.Qualification?.Trim()),
                EmploymentStatus = NullIfBlank(dto.EmploymentStatus?.Trim()),
                IsSaudi = dto.IsSaudi,
                IsActive = dto.IsActive,
                UserId = string.IsNullOrEmpty(dto.UserId) ? null : dto.UserId
            };

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            // Reload to fetch navigation properties
            return await GetEmployeeByIdAsync(employee.Id) ?? dto;
        }

        public async Task<bool> UpdateEmployeeAsync(EmployeeDto dto)
        {
            var employee = await _context.Employees.FindAsync(dto.Id);
            if (employee == null) return false;

            employee.FullNameEn = dto.FullNameEn;
            employee.FullNameAr = dto.FullNameAr;
            employee.PhoneNumber = dto.PhoneNumber;
            employee.Role = dto.Role;
            employee.DepartmentId = dto.DepartmentId;
            employee.JoinDate = dto.JoinDate;
            employee.Salary = dto.Salary;
            employee.Rating = dto.Rating;
            employee.EmployeeCode = NullIfBlank(dto.EmployeeCode?.Trim());
            employee.BirthDate = dto.BirthDate;
            employee.EmployeeGroup = NullIfBlank(dto.EmployeeGroup?.Trim());
            employee.Nationality = NullIfBlank(dto.Nationality?.Trim());
            employee.Qualification = NullIfBlank(dto.Qualification?.Trim());
            employee.EmploymentStatus = NullIfBlank(dto.EmploymentStatus?.Trim());
            employee.IsSaudi = dto.IsSaudi;
            employee.IsActive = dto.IsActive;
            employee.UserId = string.IsNullOrEmpty(dto.UserId) ? null : dto.UserId;

            _context.Entry(employee).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteEmployeeAsync(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return false;

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();
            return true;
        }
        #endregion

        #region Employee Evaluation CRUD
        public async Task<IEnumerable<EmployeeEvaluationDto>> GetAllEvaluationsAsync()
        {
            var evaluations = await _context.EmployeeEvaluations
                .Include(ee => ee.Employee)
                .ToListAsync();

            return evaluations.Select(ee => MapToEvaluationDto(ee));
        }

        // Backs the Employees page's Evaluations tab table.
        public async Task<PagedResultDto<EmployeeEvaluationDto>> GetEvaluationsPagedAsync(int page, int pageSize, string? search)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var evaluations = await _context.EmployeeEvaluations
                .Include(ee => ee.Employee)
                .ToListAsync();

            var dtos = evaluations.Select(ee => MapToEvaluationDto(ee)).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                dtos = dtos.Where(ee =>
                    Contains(ee.EmployeeName, term) ||
                    Contains(ee.NotesEn, term) ||
                    Contains(ee.NotesAr, term));
            }

            var ordered = dtos.OrderByDescending(ee => ee.Id).ToList();
            var totalCount = ordered.Count;

            var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return new PagedResultDto<EmployeeEvaluationDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<EmployeeEvaluationDto?> GetEvaluationByIdAsync(int id)
        {
            var evaluation = await _context.EmployeeEvaluations
                .Include(ee => ee.Employee)
                .FirstOrDefaultAsync(ee => ee.Id == id);

            if (evaluation == null) return null;
            return MapToEvaluationDto(evaluation);
        }

        public async Task<EmployeeEvaluationDto> CreateEvaluationAsync(EmployeeEvaluationDto dto)
        {
            var evaluation = new EmployeeEvaluation
            {
                EmployeeId = dto.EmployeeId,
                EvaluationDate = dto.EvaluationDate,
                EvaluationScore = dto.EvaluationScore,
                NotesEn = dto.NotesEn,
                NotesAr = dto.NotesAr
            };

            _context.EmployeeEvaluations.Add(evaluation);
            await _context.SaveChangesAsync();

            // Reload to fetch navigation
            return await GetEvaluationByIdAsync(evaluation.Id) ?? dto;
        }

        public async Task<bool> UpdateEvaluationAsync(EmployeeEvaluationDto dto)
        {
            var evaluation = await _context.EmployeeEvaluations.FindAsync(dto.Id);
            if (evaluation == null) return false;

            evaluation.EmployeeId = dto.EmployeeId;
            evaluation.EvaluationDate = dto.EvaluationDate;
            evaluation.EvaluationScore = dto.EvaluationScore;
            evaluation.NotesEn = dto.NotesEn;
            evaluation.NotesAr = dto.NotesAr;

            _context.Entry(evaluation).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteEvaluationAsync(int id)
        {
            var evaluation = await _context.EmployeeEvaluations.FindAsync(id);
            if (evaluation == null) return false;

            _context.EmployeeEvaluations.Remove(evaluation);
            await _context.SaveChangesAsync();
            return true;
        }
        #endregion

        #region HR KPIs Calculator
        // Computes Rawahel's "HR: current employees" workbook the way its formulas do: everything
        // counts the employees on the payroll (IsActive - AX status "Working"), and tenure and age
        // are measured at asOf (today unless given, e.g. the workbook's own snapshot date).
        public async Task<HrKpisDto> GetHrKpisAsync(DateTime? asOf = null)
        {
            var at = (asOf ?? DateTime.UtcNow.AddHours(3)).Date; // Saudi calendar day

            var all = await _context.Employees.AsNoTracking()
                .Select(e => new
                {
                    e.IsActive,
                    e.IsSaudi,
                    e.JoinDate,
                    e.BirthDate,
                    e.EmployeeGroup,
                    e.Nationality,
                    e.Qualification,
                    e.Salary,
                    e.Rating,
                    Department = e.Department != null ? e.Department.NameAr : null
                })
                .ToListAsync();

            var staff = all.Where(e => e.IsActive).ToList();
            int headcount = staff.Count;
            // Rounded half away from zero, as Excel displays it (31.25% -> 31.3%).
            double Pct(int part, int whole) => whole == 0 ? 0 : Math.Round(part * 100.0 / whole, 1, MidpointRounding.AwayFromZero);
            static string Clean(string? v) => (v ?? string.Empty).Trim();

            var dto = new HrKpisDto
            {
                HasData = headcount > 0,
                AsOf = at,
                Headcount = headcount,
                InactiveCount = all.Count - headcount
            };
            if (headcount == 0) return dto;

            bool IsDriver(string? group)
            {
                var g = Clean(group);
                return g.IndexOf("DRIV", StringComparison.OrdinalIgnoreCase) >= 0 || g.Contains("سائق");
            }
            bool IsDegree(string? qualification)
            {
                var q = Clean(qualification);
                return q.Contains("بكالوريوس") || q.Contains("جامعي") || q.Contains("ماجستير") || q.Contains("دكتوراه") ||
                       q.IndexOf("bachelor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       q.IndexOf("master", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       q.IndexOf("phd", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            // Row 1 - headcount, Saudization, drivers, nationalities
            dto.SaudiCount = staff.Count(e => e.IsSaudi);
            dto.SaudizationPercent = Pct(dto.SaudiCount, headcount);
            dto.DriversCount = staff.Count(e => IsDriver(e.EmployeeGroup));
            dto.DriversSharePercent = Pct(dto.DriversCount, headcount);
            dto.NationalitiesCount = staff.Select(e => Clean(e.Nationality)).Where(n => n.Length > 0).Distinct().Count();

            // Row 2 - tenure and age
            dto.AvgTenureYears = Math.Round(staff.Average(e => (at - e.JoinDate.Date).TotalDays) / 365.25, 2, MidpointRounding.AwayFromZero);
            dto.JoinedLast12Months = staff.Count(e => e.JoinDate.Date > at.AddYears(-1));
            dto.TenPlusYearsCount = staff.Count(e => e.JoinDate.Date <= at.AddYears(-10));
            var born = staff.Where(e => e.BirthDate.HasValue).Select(e => e.BirthDate!.Value.Date).ToList();
            if (born.Count > 0)
                dto.AvgAgeYears = Math.Round(born.Average(b => (at - b).TotalDays) / 365.25, 2, MidpointRounding.AwayFromZero);
            dto.Under30Count = born.Count(b => b > at.AddYears(-30));
            dto.Age50PlusCount = born.Count(b => b <= at.AddYears(-50));

            // Row 3 - departments, education, payroll, ratings
            dto.DepartmentsCount = staff.Select(e => Clean(e.Department)).Where(d => d.Length > 0).Distinct().Count();
            dto.BachelorOrHigherCount = staff.Count(e => IsDegree(e.Qualification));
            dto.Payroll = staff.Sum(e => e.Salary);
            dto.AvgSalary = Math.Round(dto.Payroll / headcount, 0, MidpointRounding.AwayFromZero);
            dto.RatedCount = staff.Count(e => e.Rating.HasValue);
            dto.RatingCoveragePercent = Pct(dto.RatedCount, headcount);

            // Details
            HrCountItemDto Item(string label, int count) => new() { Label = label, Count = count, SharePercentage = Pct(count, headcount) };

            dto.NationalitySplit = new List<HrCountItemDto>
            {
                Item("Saudi", dto.SaudiCount),
                Item("Non-Saudi", headcount - dto.SaudiCount)
            };

            dto.EmployeeGroups = staff
                .GroupBy(e => Clean(e.EmployeeGroup) is { Length: > 0 } g ? g : "-")
                .Select(g => Item(g.Key, g.Count()))
                .OrderByDescending(i => i.Count).ThenBy(i => i.Label)
                .ToList();

            dto.AgeBands = new List<HrCountItemDto>
            {
                Item("Under 30", dto.Under30Count),
                Item("30 to 39", born.Count(b => b > at.AddYears(-40) && b <= at.AddYears(-30))),
                Item("40 to 49", born.Count(b => b > at.AddYears(-50) && b <= at.AddYears(-40))),
                Item("50 and over", dto.Age50PlusCount)
            };

            dto.TopNationalities = staff
                .GroupBy(e => Clean(e.Nationality) is { Length: > 0 } n ? n : "-")
                .Select(g => Item(g.Key, g.Count()))
                .OrderByDescending(i => i.Count).ThenBy(i => i.Label)
                .Take(10)
                .ToList();

            dto.Departments = staff
                .GroupBy(e => Clean(e.Department) is { Length: > 0 } d ? d : "-")
                .Select(g =>
                {
                    int count = g.Count(), saudi = g.Count(e => e.IsSaudi);
                    return new HrDepartmentRowDto
                    {
                        Department = g.Key,
                        Headcount = count,
                        SaudiCount = saudi,
                        SaudizationPercent = Pct(saudi, count),
                        Payroll = g.Sum(e => e.Salary)
                    };
                })
                .OrderByDescending(d => d.Headcount).ThenBy(d => d.Department)
                .ToList();

            return dto;
        }
        #endregion

        private static bool Contains(string? haystack, string term) =>
            !string.IsNullOrEmpty(haystack) && haystack.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;

        #region Mappers
        private static EmployeeDto MapToEmployeeDto(Employee e)
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "ar";
            return new EmployeeDto
            {
                Id = e.Id,
                FullNameEn = e.FullNameEn,
                FullNameAr = e.FullNameAr,
                PhoneNumber = e.PhoneNumber,
                Role = e.Role,
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department != null ? (isAr ? e.Department.NameAr : e.Department.NameEn) : string.Empty,
                DepartmentNameEn = e.Department != null ? e.Department.NameEn : string.Empty,
                DepartmentNameAr = e.Department != null ? e.Department.NameAr : string.Empty,
                JoinDate = e.JoinDate,
                Salary = e.Salary,
                Rating = e.Rating,
                EmployeeCode = e.EmployeeCode,
                BirthDate = e.BirthDate,
                EmployeeGroup = e.EmployeeGroup,
                Nationality = e.Nationality,
                Qualification = e.Qualification,
                EmploymentStatus = e.EmploymentStatus,
                IsSaudi = e.IsSaudi,
                IsActive = e.IsActive,
                UserId = e.UserId,
                UserName = e.User != null ? e.User.UserName ?? string.Empty : string.Empty,
                AssignedTasksCount = e.User != null && e.User.AssignedTasks != null ? e.User.AssignedTasks.Count : 0,
                FullName = isAr ? e.FullNameAr : e.FullNameEn
            };
        }

        private static EmployeeEvaluationDto MapToEvaluationDto(EmployeeEvaluation ee)
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "ar";
            return new EmployeeEvaluationDto
            {
                Id = ee.Id,
                EmployeeId = ee.EmployeeId,
                EmployeeName = ee.Employee != null ? (isAr ? ee.Employee.FullNameAr : ee.Employee.FullNameEn) : string.Empty,
                EvaluationDate = ee.EvaluationDate,
                EvaluationScore = ee.EvaluationScore,
                NotesEn = ee.NotesEn,
                NotesAr = ee.NotesAr,
                Notes = isAr ? ee.NotesAr : ee.NotesEn
            };
        }
        #endregion
        #region Bulk upload (AX employee roster)
        // Imports the AX "current employees" roster (or the older hand-filled HR template): one row
        // per employee. The file is a snapshot of who is on the payroll, so:
        //   - an employee already on file is matched on the AX employee number (or, for files without
        //     one, the Arabic name) and updated rather than duplicated;
        //   - departments named in the sheet are created on the fly;
        //   - anyone on file who is active but missing from the uploaded roster is marked as no longer
        //     working (records are kept: they carry evaluations and system accounts).
        public async Task<ExcelImportResultDto> BulkUploadEmployeesAsync(System.IO.Stream excelStream)
        {
            var departments = await _context.Departments.ToListAsync();
            var employees = await _context.Employees.ToListAsync();
            var byCode = employees.Where(e => !string.IsNullOrWhiteSpace(e.EmployeeCode))
                .GroupBy(e => e.EmployeeCode!.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<Employee>();
            var today = DateTime.UtcNow.AddHours(3).Date;
            int deactivated = 0;

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.Hr,
                async row =>
                {
                    var nameAr = Truncate(row.GetString(DepartmentTemplates.HrEmployeeName), 150);
                    var nameEn = Truncate(row.GetString(DepartmentTemplates.HrEmployeeNameEn), 150);
                    if (string.IsNullOrWhiteSpace(nameAr)) nameAr = nameEn;
                    if (string.IsNullOrWhiteSpace(nameAr))
                        return ExcelRowOutcomeResult.Skipped("اسم الموظف مطلوب.", "Arabic Name");
                    if (string.IsNullOrWhiteSpace(nameEn)) nameEn = nameAr;

                    var joinDate = row.GetDate(DepartmentTemplates.HrJoinDate);
                    if (joinDate == null)
                        return ExcelRowOutcomeResult.Skipped("تاريخ التعيين غير مقروء. استخدم الصيغة يوم/شهر/سنة.", "Work start date");
                    if (joinDate.Value.Date > today)
                        return ExcelRowOutcomeResult.Skipped("تاريخ التعيين في المستقبل.", "Work start date");

                    var departmentName = Truncate(row.GetString(DepartmentTemplates.HrDepartment), 100);
                    if (string.IsNullOrWhiteSpace(departmentName))
                        return ExcelRowOutcomeResult.Skipped("الإدارة مطلوبة.", "Department");

                    var department = departments.FirstOrDefault(d =>
                        string.Equals(d.NameAr, departmentName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(d.NameEn, departmentName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(d.Code, departmentName, StringComparison.OrdinalIgnoreCase));
                    if (department == null)
                    {
                        department = new Department
                        {
                            NameAr = departmentName,
                            NameEn = departmentName,
                            Code = $"DEP-{departments.Count + 1:D3}",
                            IsCompliant = true
                        };
                        _context.Departments.Add(department);
                        departments.Add(department);
                    }

                    var code = Truncate(row.GetString(DepartmentTemplates.HrEmployeeCode), 30);
                    var role = Truncate(row.GetString(DepartmentTemplates.HrJobTitle), 100);
                    if (string.IsNullOrWhiteSpace(role)) role = "موظف";

                    var phone = Truncate(row.GetString(DepartmentTemplates.HrPhone), 20);
                    if (string.IsNullOrWhiteSpace(phone)) phone = "-";

                    var salary = row.GetDecimal(DepartmentTemplates.HrSalary) ?? 0m;
                    if (salary < 0) salary = 0m;

                    // Blank stays blank: the dashboard reports how many employees were rated.
                    int? rating = row.GetInt(DepartmentTemplates.HrRating);
                    if (rating is < 1 or > 5) rating = null;

                    var birthDate = row.GetDate(DepartmentTemplates.HrBirthDate);
                    if (birthDate != null && birthDate.Value.Date >= today) birthDate = null;

                    var nationality = Truncate(row.GetString(DepartmentTemplates.HrNationality), 60);
                    var status = Truncate(row.GetString(DepartmentTemplates.HrEmploymentStatus), 50);

                    Employee? existing = null;
                    if (!string.IsNullOrWhiteSpace(code)) byCode.TryGetValue(code, out existing);
                    existing ??= employees.FirstOrDefault(e =>
                        string.IsNullOrWhiteSpace(e.EmployeeCode) &&
                        string.Equals(e.FullNameAr, nameAr, StringComparison.OrdinalIgnoreCase));

                    var isNew = existing == null;
                    var employee = existing ?? new Employee();
                    employee.EmployeeCode = string.IsNullOrWhiteSpace(code) ? employee.EmployeeCode : code;
                    employee.FullNameAr = nameAr;
                    employee.FullNameEn = nameEn;
                    employee.Role = role;
                    employee.Department = department;
                    employee.JoinDate = joinDate.Value.Date;
                    employee.BirthDate = birthDate?.Date;
                    employee.EmployeeGroup = NullIfBlank(Truncate(row.GetString(DepartmentTemplates.HrEmployeeGroup), 50));
                    employee.Nationality = NullIfBlank(nationality);
                    employee.Qualification = NullIfBlank(Truncate(row.GetString(DepartmentTemplates.HrQualification), 60));
                    employee.EmploymentStatus = NullIfBlank(status);
                    employee.Salary = salary;
                    employee.Rating = rating;
                    employee.IsSaudi = ParseIsSaudi(nationality);
                    employee.IsActive = ParseIsActive(status);
                    if (isNew || phone != "-") employee.PhoneNumber = phone;

                    seen.Add(employee);
                    if (isNew)
                    {
                        _context.Employees.Add(employee);
                        employees.Add(employee);
                        if (!string.IsNullOrWhiteSpace(employee.EmployeeCode)) byCode[employee.EmployeeCode] = employee;
                    }

                    await System.Threading.Tasks.Task.CompletedTask;
                    return isNew ? ExcelRowOutcomeResult.Inserted() : ExcelRowOutcomeResult.Updated();
                },
                async () =>
                {
                    // Only a roster that actually imported people may retire the ones it omits.
                    if (seen.Count > 0)
                    {
                        foreach (var e in employees.Where(e => e.IsActive && !seen.Contains(e)))
                        {
                            e.IsActive = false;
                            deactivated++;
                        }
                    }
                    await _context.SaveChangesAsync();
                },
                _logger);

            if (result.Success && seen.Count > 0)
            {
                result.Message += deactivated > 0
                    ? $" تم اعتبار {deactivated} موظف غير موجود في الكشف المرفوع خارج الخدمة."
                    : " الكشف المرفوع يغطي كل الموظفين المسجلين.";
            }
            return result;
        }

        private static string Truncate(string? value, int max)
        {
            var v = (value ?? string.Empty).Trim();
            return v.Length > max ? v.Substring(0, max) : v;
        }

        private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

        private static bool ParseIsSaudi(string? raw)
        {
            var value = (raw ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(value)) return false;
            // "غير سعودي" contains "سعودي", so the negation has to be checked first.
            if (value.Contains("غير") || value.IndexOf("non", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return value.Contains("سعودي") || value.IndexOf("saudi", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // AX writes "Working" for everyone on the payroll; blank (older template) also means active.
        private static bool ParseIsActive(string? raw)
        {
            var value = (raw ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(value)) return true;
            if (value.Equals("Working", StringComparison.OrdinalIgnoreCase) || value.Contains("على رأس العمل") ||
                value.Equals("Active", StringComparison.OrdinalIgnoreCase) || value.Equals("نشط"))
                return true;
            if (value.Contains("منته") || value.Contains("مستقيل") || value.Contains("مفصول") ||
                value.Contains("ترك") || value.Contains("مغادر") ||
                value.IndexOf("resign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("terminat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("inactive", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("left", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("end", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;
            return true;
        }
        #endregion
    }
}
