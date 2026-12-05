using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewFeature.Models;
using NewFeature.Services;
using NewFeature.Services.ExcelImport;

namespace NewFeature.Controllers
{
    // Maintenance department's AX parts journal: template, upload, the page's index + CRUD and
    // the KPIs the executive dashboard reads.
    [ApiController]
    [Route("api/maintenance-parts")]
    [AllowAnonymous]
    public class MaintenancePartsController : ControllerBase
    {
        private readonly IMaintenancePartsService _service;

        public MaintenancePartsController(IMaintenancePartsService service)
        {
            _service = service;
        }

        [HttpGet("template")]
        public IActionResult DownloadTemplate()
        {
            var bytes = ExcelTemplateWriter.Build(
                "نموذج قطع الغيار والمواد - إدارة الصيانة",
                new[]
                {
                    new ExcelTemplateSheetSpec
                    {
                        Definition = DepartmentTemplates.MaintenanceParts,
                        SheetName = "Data"
                    }
                },
                new[]
                {
                    "• مصروف الصيانة، أوامر العمل، والمصروف لكل أمر",
                    "• مصروف السنة السابقة والحالية، والتغير عن نفس الفترة من السنة السابقة",
                    "• نسبة الصيانة الطارئة والدورية، وإصلاح الحوادث والإطارات والبطاريات والتجديد",
                    "• الحافلات التي تمت صيانتها والمصروف لكل حافلة، والسطور والمرتجع والأصناف",
                    "• المصروف حسب الفئة ونظام المركبة ومجموعة الصنف، شهرياً، وأعلى 10 حافلات",
                    "",
                    "ملاحظات:",
                    "- هذه يومية أصناف المشاريع لأوامر العمل من AX كما هي؛ يمكن رفع ملف حزمة المؤشرات مباشرة وسيُقرأ منه تبويب Data.",
                    "- المصروف = قيمة التكلفة (Cost Value) بعكس الإشارة، والسطر بكمية موجبة أو صفر مرتجع للمستودع.",
                    "- الرفع يستبدل كل السطور المسجلة في الفترة التي يغطيها الملف، فإعادة رفع نفس الفترة لا تكرر البيانات.",
                    "- الحافلات تُعرف بمقارنة Object بالرقم التسلسلي (COMP. Serial) في سجل الحافلات، لذلك ارفع سجل الأسطول أولاً.",
                    "- الأعمدة الإلزامية: Object و Work order و Date و Cost Value."
                });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Maintenance_Parts_Template.xlsx");
        }

        [HttpPost("bulk-upload")]
        public async Task<IActionResult> BulkUpload(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("لم يتم اختيار أي ملف.");
            if (!ExcelCompatibility.IsSupportedExcelFile(file.FileName, file.ContentType))
                return BadRequest("الملفات المدعومة هي .xlsx و .xls فقط.");

            using var rawStream = file.OpenReadStream();
            using var stream = ExcelCompatibility.EnsureXlsxStream(rawStream);
            var result = await _service.BulkUploadAsync(stream);

            if (!result.Success) return UnprocessableEntity(result);
            return Ok(result);
        }

        #region Lines: index + CRUD (the Maintenance page)
        [HttpGet("records")]
        public async Task<ActionResult<PagedResultDto<MaintenancePartLineDto>>> GetRecords(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            return Ok(await _service.GetLinesPagedAsync(page, pageSize, search, fromDate, toDate));
        }

        [HttpGet("records/{id:int}")]
        public async Task<ActionResult<MaintenancePartLineDto>> GetRecord(int id)
        {
            var line = await _service.GetLineAsync(id);
            return line == null ? NotFound() : Ok(line);
        }

        [HttpPost("records")]
        public async Task<IActionResult> CreateRecord([FromBody] MaintenancePartLineDto dto)
        {
            var result = await _service.CreateLineAsync(dto);
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return CreatedAtAction(nameof(GetRecord), new { id = result.Item!.Id }, result.Item);
        }

        [HttpPut("records/{id:int}")]
        public async Task<IActionResult> UpdateRecord(int id, [FromBody] MaintenancePartLineDto dto)
        {
            var result = await _service.UpdateLineAsync(id, dto);
            if (result.NotFound) return NotFound();
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return Ok(result.Item);
        }

        [HttpDelete("records/{id:int}")]
        public async Task<IActionResult> DeleteRecord(int id)
        {
            return await _service.DeleteLineAsync(id) ? NoContent() : NotFound();
        }
        #endregion

        // Read by the executive dashboard. asOf compares the figures at an earlier date.
        [HttpGet("kpis")]
        public async Task<ActionResult<MaintenancePartsKpisDto>> GetKpis([FromQuery] DateTime? asOf = null)
        {
            return Ok(await _service.GetKpisAsync(asOf));
        }
    }
}
