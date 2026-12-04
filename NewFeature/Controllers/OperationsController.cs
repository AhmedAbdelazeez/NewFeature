using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewFeature.Models;
using NewFeature.Services;
using NewFeature.Services.ExcelImport;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NewFeature.Controllers
{
    [ApiController]
    [Route("api/[controller]")]

    [AllowAnonymous]
    public class OperationsController : ControllerBase
    {
        private readonly IOperationsService _operationsService;

        public OperationsController(IOperationsService operationsService)
        {
            _operationsService = operationsService;
        }

        // The downloadable template, generated from the very definition the importer validates
        // against - so a file the user downloads here can never be rejected for a column the
        // template itself produced.
        [HttpGet("template")]
        public IActionResult DownloadTemplate()
        {
            var bytes = ExcelTemplateWriter.Build(
                "نموذج أوامر التشغيل - إدارة العمليات",
                new[]
                {
                    new ExcelTemplateSheetSpec
                    {
                        Definition = DepartmentTemplates.Operations,
                        SheetName = "Operations"
                    }
                },
                new[]
                {
                    "• الرحلات، نسبة التنفيذ، نسبة الإلغاء، الرحلات التي بدأت ولم تغلق",
                    "• الرحلات يومياً، ورحلات السنة الحالية مقارنة بنفس الفترة من السنة السابقة",
                    "• الديزل والكيلومترات المخططة، الديزل لكل 100 كم ولكل رحلة",
                    "• العملاء، الحافلات، السائقون، المسارات، الرحلات بسائقين، ومبلغ الرحلات",
                    "• توزيع الحالات، أكبر العملاء، الرحلات شهرياً، وأعلى 10 مسارات",
                    "",
                    "ملاحظات:",
                    "- هذا هو تقرير التشغيل (Operation Report) من AX كما هو؛ يمكن رفع ملف حزمة المؤشرات مباشرة وسيُقرأ منه تبويب Data.",
                    "- الرفع يستبدل كل الرحلات المسجلة في الفترة التي يغطيها الملف (من أول تاريخ لآخر تاريخ فيه)، فإعادة رفع نفس الفترة لا تكرر البيانات.",
                    "- كل صف رحلة، حتى لو تكرر نفس أمر الإيجار والحافلة في نفس اليوم.",
                    "- الأعمدة الإلزامية: Rent Order و Bus number و DELV. Date و Completion فقط."
                });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Operations_Template.xlsx");
        }

        // The Operations department's single bulk upload: the approved dispatch-log template
        // (one row per bus assigned to a rental order on a day). The separate drivers-roster and
        // route-scheduling uploads were removed - the department now works from one template.
        [HttpPost("bulk-upload")]
        public async Task<IActionResult> BulkUploadDispatchLog(Microsoft.AspNetCore.Http.IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("لم يتم اختيار أي ملف.");
            if (!ExcelCompatibility.IsSupportedExcelFile(file.FileName, file.ContentType))
                return BadRequest("الملفات المدعومة هي .xlsx و .xls فقط.");

            using var rawStream = file.OpenReadStream();
            using var stream = ExcelCompatibility.EnsureXlsxStream(rawStream);
            var result = await _operationsService.BulkUploadDispatchLogAsync(stream);

            // A template/header problem is the uploader's mistake, not a server fault - report it
            // as 422 so the page can surface the message instead of a generic failure.
            if (!result.Success) return UnprocessableEntity(result);
            return Ok(result);
        }

        #region Dispatch records: index + CRUD (the Operations page)
        [HttpGet("records")]
        public async Task<ActionResult<PagedResultDto<OperationsDispatchRecordDto>>> GetRecords(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] System.DateTime? fromDate = null,
            [FromQuery] System.DateTime? toDate = null)
        {
            return Ok(await _operationsService.GetDispatchRecordsPagedAsync(page, pageSize, search, fromDate, toDate));
        }

        [HttpGet("records/{id:int}")]
        public async Task<ActionResult<OperationsDispatchRecordDto>> GetRecord(int id)
        {
            var record = await _operationsService.GetDispatchRecordAsync(id);
            return record == null ? NotFound() : Ok(record);
        }

        [HttpPost("records")]
        public async Task<IActionResult> CreateRecord([FromBody] OperationsDispatchRecordDto dto)
        {
            var result = await _operationsService.CreateDispatchRecordAsync(dto);
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return CreatedAtAction(nameof(GetRecord), new { id = result.Item!.Id }, result.Item);
        }

        [HttpPut("records/{id:int}")]
        public async Task<IActionResult> UpdateRecord(int id, [FromBody] OperationsDispatchRecordDto dto)
        {
            var result = await _operationsService.UpdateDispatchRecordAsync(id, dto);
            if (result.NotFound) return NotFound();
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return Ok(result.Item);
        }

        [HttpDelete("records/{id:int}")]
        public async Task<IActionResult> DeleteRecord(int id)
        {
            return await _operationsService.DeleteDispatchRecordAsync(id) ? NoContent() : NotFound();
        }
        #endregion

        #region KPIs (read by the executive dashboard)
        [HttpGet("kpis")]
        public async Task<ActionResult<OperationsKpisDto>> GetOperationsKpis()
        {
            var kpis = await _operationsService.GetOperationsKpisAsync();
            return Ok(kpis);
        }

        #endregion
    }
}
