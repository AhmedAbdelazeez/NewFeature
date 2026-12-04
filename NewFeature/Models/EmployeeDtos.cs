using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NewFeature.Models
{
    public class EmployeeDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "English Name is required")]
        public string FullNameEn { get; set; } = string.Empty;

        [Required(ErrorMessage = "Arabic Name is required")]
        public string FullNameAr { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone Number is required")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Role is required")]
        public string Role { get; set; } = string.Empty;

        [Required(ErrorMessage = "Department is required")]
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        [Required(ErrorMessage = "Join Date is required")]
        public DateTime JoinDate { get; set; }

        [Required(ErrorMessage = "Salary is required")]
        public decimal Salary { get; set; }

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public int? Rating { get; set; }

        // AX roster fields (optional)
        public string? EmployeeCode { get; set; }
        public DateTime? BirthDate { get; set; }
        public string? EmployeeGroup { get; set; }
        public string? Nationality { get; set; }
        public string? Qualification { get; set; }
        public string? EmploymentStatus { get; set; }

        public bool IsSaudi { get; set; }
        public bool IsActive { get; set; } = true;

        public string? UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        
        public int AssignedTasksCount { get; set; }

        public string FullName { get; set; } = string.Empty;
    }

    public class EmployeeEvaluationDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Employee selection is required")]
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Evaluation Date is required")]
        public DateTime EvaluationDate { get; set; }

        [Required(ErrorMessage = "Evaluation Score is required")]
        public double EvaluationScore { get; set; }

        [Required(ErrorMessage = "English Notes are required")]
        public string NotesEn { get; set; } = string.Empty;

        [Required(ErrorMessage = "Arabic Notes are required")]
        public string NotesAr { get; set; } = string.Empty;

        public string Notes { get; set; } = string.Empty;
    }

    // The eighteen indicators of Rawahel's "HR: current employees" workbook (AX roster snapshot),
    // in its three rows of six, plus the detail tables behind its charts. Every figure counts only
    // employees on the payroll (IsActive, AX status "Working") and ages/tenures are measured at AsOf.
    public class HrKpisDto
    {
        public bool HasData { get; set; }
        public DateTime AsOf { get; set; }

        // Row 1
        public int Headcount { get; set; }
        public int SaudiCount { get; set; }
        public double SaudizationPercent { get; set; }
        public int DriversCount { get; set; }
        public double DriversSharePercent { get; set; }
        public int NationalitiesCount { get; set; }

        // Row 2
        public double AvgTenureYears { get; set; }
        public int JoinedLast12Months { get; set; }
        public int TenPlusYearsCount { get; set; }
        public double AvgAgeYears { get; set; }
        public int Under30Count { get; set; }
        public int Age50PlusCount { get; set; }

        // Row 3
        public int DepartmentsCount { get; set; }
        public int BachelorOrHigherCount { get; set; }
        public decimal Payroll { get; set; }
        public decimal AvgSalary { get; set; }
        public int RatedCount { get; set; }
        public double RatingCoveragePercent { get; set; }

        // On file but no longer working (left, or missing from the latest uploaded roster).
        public int InactiveCount { get; set; }

        // Details
        public List<HrCountItemDto> NationalitySplit { get; set; } = new();
        public List<HrCountItemDto> EmployeeGroups { get; set; } = new();
        public List<HrCountItemDto> AgeBands { get; set; } = new();
        public List<HrCountItemDto> TopNationalities { get; set; } = new();
        public List<HrDepartmentRowDto> Departments { get; set; } = new();
    }

    public class HrCountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public double SharePercentage { get; set; }
    }

    public class HrDepartmentRowDto
    {
        public string Department { get; set; } = string.Empty;
        public int Headcount { get; set; }
        public int SaudiCount { get; set; }
        public double SaudizationPercent { get; set; }
        public decimal Payroll { get; set; }
    }
}
