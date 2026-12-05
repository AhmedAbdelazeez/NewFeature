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
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    public class WarehouseController : ControllerBase
    {
        private readonly IWarehouseService _warehouseService;

        public WarehouseController(IWarehouseService warehouseService)
        {
            _warehouseService = warehouseService;
        }

        // The downloadable template, generated from the very definition the importer validates
        // against.
        [HttpGet("template")]
        public IActionResult DownloadTemplate()
        {
            var bytes = ExcelTemplateWriter.Build(
                "نموذج قيمة المخزون - إدارة التخزين",
                new[]
                {
                    new ExcelTemplateSheetSpec
                    {
                        Definition = DepartmentTemplates.WarehouseStock,
                        SheetName = "Data"
                    }
                },
                new[]
                {
                    "• قيمة المخزون في آخر نهاية شهر، والتغير عن الشهر السابق وعن نهاية السنة السابقة",
                    "• متوسط المخزون للسنة الحالية والسابقة، وأعلى نهاية شهر",
                    "• قيمة المستودع الرئيسي والعهد والزجاج والعدة وقطع الغيار المصانة، ونسبة العهد",
                    "• عدد الأسطر والأصناف والمستودعات، والأسطر السالبة وقيمتها، والأسطر بدون قيمة",
                    "• القيمة حسب مجموعة المستودع ومجموعة الصنف، والمخزون شهرياً",
                    "",
                    "ملاحظات:",
                    "- هذا تقرير قيمة المخزون (Inventory value) من AX كما هو؛ يمكن رفع ملف حزمة المؤشرات مباشرة وسيُقرأ منه تبويب Data.",
                    "- كل سطر = صنف في مستودع في نهاية شهر (Audit Date).",
                    "- الرفع يستبدل أرصدة كل نهاية شهر موجودة في الملف، فإعادة رفع نفس الشهر لا تكرر البيانات، والأشهر غير الموجودة في الملف لا تتغير.",
                    "- إذا لم يكن عمود Warehouse Group موجوداً تُؤخذ المجموعة من تبويب Warehouses في نفس الملف.",
                    "- الأعمدة الإلزامية: Item number و Cost amount و Audit Date."
                });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Warehouse_Stock_Template.xlsx");
        }

        [HttpPost("bulk-upload")]
        public async Task<IActionResult> BulkUpload(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("لم يتم اختيار أي ملف.");
            if (!ExcelCompatibility.IsSupportedExcelFile(file.FileName, file.ContentType))
                return BadRequest("الملفات المدعومة هي .xlsx و .xls فقط.");

            using var rawStream = file.OpenReadStream();
            using var stream = ExcelCompatibility.EnsureXlsxStream(rawStream);
            var result = await _warehouseService.BulkUploadStockAsync(stream);

            if (!result.Success) return UnprocessableEntity(result);
            return Ok(result);
        }

        #region Stock lines: index + CRUD (the Warehouse page)
        [HttpGet("records")]
        public async Task<ActionResult<PagedResultDto<WarehouseStockLineDto>>> GetRecords(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            return Ok(await _warehouseService.GetStockLinesPagedAsync(page, pageSize, search, fromDate, toDate));
        }

        [HttpGet("records/{id:int}")]
        public async Task<ActionResult<WarehouseStockLineDto>> GetRecord(int id)
        {
            var line = await _warehouseService.GetStockLineAsync(id);
            return line == null ? NotFound() : Ok(line);
        }

        [HttpPost("records")]
        public async Task<IActionResult> CreateRecord([FromBody] WarehouseStockLineDto dto)
        {
            var result = await _warehouseService.CreateStockLineAsync(dto);
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return CreatedAtAction(nameof(GetRecord), new { id = result.Item!.Id }, result.Item);
        }

        [HttpPut("records/{id:int}")]
        public async Task<IActionResult> UpdateRecord(int id, [FromBody] WarehouseStockLineDto dto)
        {
            var result = await _warehouseService.UpdateStockLineAsync(id, dto);
            if (result.NotFound) return NotFound();
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return Ok(result.Item);
        }

        [HttpDelete("records/{id:int}")]
        public async Task<IActionResult> DeleteRecord(int id)
        {
            return await _warehouseService.DeleteStockLineAsync(id) ? NoContent() : NotFound();
        }
        #endregion

        // Read by the executive dashboard. asOf compares the figures at an earlier date.
        [HttpGet("kpis")]
        public async Task<ActionResult<WarehouseKpisDto>> GetKpis([FromQuery] DateTime? asOf = null)
        {
            return Ok(await _warehouseService.GetWarehouseKpisAsync(asOf));
        }
    }
}
