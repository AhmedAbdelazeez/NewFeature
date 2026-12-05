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
    // Sales department's AX rent order lines: template, upload, the page's index + CRUD and the
    // KPIs the executive dashboard reads.
    [ApiController]
    [Route("api/sales-orders")]
    [AllowAnonymous]
    public class SalesOrdersController : ControllerBase
    {
        private readonly ISalesOrdersService _service;

        public SalesOrdersController(ISalesOrdersService service)
        {
            _service = service;
        }

        [HttpGet("template")]
        public IActionResult DownloadTemplate()
        {
            var bytes = ExcelTemplateWriter.Build(
                "نموذج بنود أوامر الإيجار - إدارة المبيعات",
                new[]
                {
                    new ExcelTemplateSheetSpec
                    {
                        Definition = DepartmentTemplates.SalesOrders,
                        SheetName = "Data"
                    }
                },
                new[]
                {
                    "• مبيعات السنة الحالية حتى آخر تاريخ، ونفس الفترة من السنة السابقة، والنمو",
                    "• مبيعات السنة السابقة كاملة، ومتوسط المبيعات الشهري، ونسبة المفوتر",
                    "• الحافلات المنفذة والمطلوبة ونسبة التنفيذ، والمبيعات لكل حافلة، والبنود وغير المفوتر منها",
                    "• قيمة غير المفوتر، العملاء، المسارات المباعة، أنواع البيع، حصة أكبر عميل، والبنود الداخلية",
                    "• المبيعات حسب نوع البيع وحالة البند والعميل، شهرياً، ونوع البيع لكل سنة",
                    "",
                    "ملاحظات:",
                    "- هذه بنود أوامر الإيجار من AX كما هي؛ يمكن رفع ملف حزمة المؤشرات مباشرة وسيُقرأ منه تبويب Data.",
                    "- المبالغ بدون ضريبة القيمة المضافة، والعميل XX يعني بنداً داخلياً ولا يُحسب ضمن العملاء.",
                    "- الرفع يستبدل كل البنود المسجلة في الفترة (تاريخ التنفيذ) التي يغطيها الملف، فإعادة رفع نفس الفترة لا تكرر البيانات.",
                    "- الأعمدة الإلزامية: DELV. Date و Rent Order NO. و Customer و Amount (excl. VAT)."
                });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Sales_Rent_Orders_Template.xlsx");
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

        #region Lines: index + CRUD (the Sales page)
        [HttpGet("records")]
        public async Task<ActionResult<PagedResultDto<SalesOrderLineDto>>> GetRecords(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            return Ok(await _service.GetLinesPagedAsync(page, pageSize, search, fromDate, toDate));
        }

        [HttpGet("records/{id:int}")]
        public async Task<ActionResult<SalesOrderLineDto>> GetRecord(int id)
        {
            var line = await _service.GetLineAsync(id);
            return line == null ? NotFound() : Ok(line);
        }

        [HttpPost("records")]
        public async Task<IActionResult> CreateRecord([FromBody] SalesOrderLineDto dto)
        {
            var result = await _service.CreateLineAsync(dto);
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return CreatedAtAction(nameof(GetRecord), new { id = result.Item!.Id }, result.Item);
        }

        [HttpPut("records/{id:int}")]
        public async Task<IActionResult> UpdateRecord(int id, [FromBody] SalesOrderLineDto dto)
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
        public async Task<ActionResult<SalesOrdersKpisDto>> GetKpis([FromQuery] DateTime? asOf = null)
        {
            return Ok(await _service.GetKpisAsync(asOf));
        }
    }
}
