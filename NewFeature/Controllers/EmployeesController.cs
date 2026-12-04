using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using NewFeature.Models;
using NewFeature.Services;

namespace NewFeature.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous] // allowing anonymous access to simplify dashboard integration (same as DashboardApiController)
    public class EmployeesController : ControllerBase
    {
        private readonly IEmployeeService _employeeService;

        public EmployeesController(IEmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        #region Employee endpoints
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EmployeeDto>>> GetEmployees()
        {
            var employees = await _employeeService.GetAllEmployeesAsync();
            return Ok(employees);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<EmployeeDto>> GetEmployee(int id)
        {
            var employee = await _employeeService.GetEmployeeByIdAsync(id);
            if (employee == null) return NotFound();
            return Ok(employee);
        }

        // ?asOf=2026-12-01 measures tenure and age at a roster's own snapshot date; default today.
        [HttpGet("kpis")]
        public async Task<ActionResult<HrKpisDto>> GetKpis([FromQuery] System.DateTime? asOf = null)
        {
            var kpis = await _employeeService.GetHrKpisAsync(asOf);
            return Ok(kpis);
        }

        // Paginated + searchable listing used by the Employees page's roster table.
        // GetEmployees() above is left untouched: the Evaluations tab's "select employee"
        // dropdown fetches the full unpaged list from it.
        [HttpGet("paged")]
        public async Task<ActionResult<PagedResultDto<EmployeeDto>>> GetEmployeesPaged(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null)
        {
            var result = await _employeeService.GetEmployeesPagedAsync(page, pageSize, search);
            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<EmployeeDto>> CreateEmployee([FromBody] EmployeeDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var created = await _employeeService.CreateEmployeeAsync(dto);
            return CreatedAtAction(nameof(GetEmployee), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEmployee(int id, [FromBody] EmployeeDto dto)
        {
            if (id != dto.Id) return BadRequest("ID mismatch");
            if (!ModelState.IsValid) return BadRequest(ModelState);
            
            var success = await _employeeService.UpdateEmployeeAsync(dto);
            if (!success) return NotFound();
            
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEmployee(int id)
        {
            var success = await _employeeService.DeleteEmployeeAsync(id);
            if (!success) return NotFound();
            
            return NoContent();
        }
        #endregion

        #region Evaluation endpoints
        [HttpGet("evaluations")]
        public async Task<ActionResult<IEnumerable<EmployeeEvaluationDto>>> GetEvaluations()
        {
            var evaluations = await _employeeService.GetAllEvaluationsAsync();
            return Ok(evaluations);
        }

        // Paginated + searchable listing used by the Employees page's Evaluations tab table.
        [HttpGet("evaluations/paged")]
        public async Task<ActionResult<PagedResultDto<EmployeeEvaluationDto>>> GetEvaluationsPaged(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null)
        {
            var result = await _employeeService.GetEvaluationsPagedAsync(page, pageSize, search);
            return Ok(result);
        }

        [HttpGet("evaluations/{id}")]
        public async Task<ActionResult<EmployeeEvaluationDto>> GetEvaluation(int id)
        {
            var evaluation = await _employeeService.GetEvaluationByIdAsync(id);
            if (evaluation == null) return NotFound();
            return Ok(evaluation);
        }

        [HttpPost("evaluations")]
        public async Task<ActionResult<EmployeeEvaluationDto>> CreateEvaluation([FromBody] EmployeeEvaluationDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var created = await _employeeService.CreateEvaluationAsync(dto);
            return CreatedAtAction(nameof(GetEvaluation), new { id = created.Id }, created);
        }

        [HttpPut("evaluations/{id}")]
        public async Task<IActionResult> UpdateEvaluation(int id, [FromBody] EmployeeEvaluationDto dto)
        {
            if (id != dto.Id) return BadRequest("ID mismatch");
            if (!ModelState.IsValid) return BadRequest(ModelState);
            
            var success = await _employeeService.UpdateEvaluationAsync(dto);
            if (!success) return NotFound();
            
            return NoContent();
        }

        [HttpDelete("evaluations/{id}")]
        public async Task<IActionResult> DeleteEvaluation(int id)
        {
            var success = await _employeeService.DeleteEvaluationAsync(id);
            if (!success) return NotFound();
            
            return NoContent();
        }
        #endregion

        // The downloadable roster template, generated from the definition the importer validates
        // against: the AX "current employees" columns, so an AX export uploads as it is.
        [HttpGet("template")]
        public IActionResult DownloadTemplate()
        {
            var bytes = NewFeature.Services.ExcelImport.ExcelTemplateWriter.Build(
                "نموذج كشف الموظفين - الموارد البشرية",
                new[]
                {
                    new NewFeature.Services.ExcelImport.ExcelTemplateSheetSpec
                    {
                        Definition = NewFeature.Services.ExcelImport.DepartmentTemplates.Hr,
                        SheetName = "Data"
                    }
                },
                new[]
                {
                    "• عدد الموظفين، الموظفون السعوديون ونسبة السعودة، السائقون ونسبتهم، عدد الجنسيات",
                    "• متوسط مدة الخدمة، المنضمون آخر 12 شهر، خدمة 10 سنوات فأكثر، متوسط العمر، أقل من 30، 50 فأكثر",
                    "• عدد الإدارات، حملة البكالوريوس فأعلى، إجمالي الرواتب ومتوسطها، عدد من تم تقييمهم ونسبتهم",
                    "• توزيع الجنسية، مجموعات الموظفين، الفئات العمرية، وجدول الإدارات",
                    "",
                    "ملاحظات:",
                    "- هذا هو تقرير الموظفين الحاليين من AX كما هو؛ يمكن رفع ملف حزمة المؤشرات مباشرة وسيُقرأ منه تبويب Data.",
                    "- الكشف لقطة لكل من على رأس العمل: يُحدَّث الموظف حسب رقم الموظف، ومن لا يظهر في الكشف الجديد يُعتبر خارج الخدمة.",
                    "- السعودي = الجنسية سعودي، والسائق = مجموعة الموظف OPDRIV، والموظف الحالي = الحالة Working.",
                    "- الأعمدة الإلزامية: Arabic Name و Department و Work start date فقط."
                });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "HR_Template.xlsx");
        }

        // Bulk upload of the AX employee roster (or the older hand-filled HR template).
        [HttpPost("bulk-upload")]
        public async Task<IActionResult> BulkUpload(Microsoft.AspNetCore.Http.IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");
            if (!ExcelCompatibility.IsSupportedExcelFile(file.FileName, file.ContentType))
                return BadRequest("Only .xlsx or .xls files are supported.");

            using var rawStream = file.OpenReadStream();
            using var stream = ExcelCompatibility.EnsureXlsxStream(rawStream);
            var result = await _employeeService.BulkUploadEmployeesAsync(stream);

            // A template/header problem is the uploader's mistake, not a server fault - report it
            // as 422 so the page can surface the message instead of a generic failure.
            if (!result.Success) return UnprocessableEntity(result);
            return Ok(result);
        }
    }
}
