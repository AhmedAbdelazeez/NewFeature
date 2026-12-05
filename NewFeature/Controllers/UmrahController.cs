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
    // Umrah department: the Umrah portal's pilgrims and vouchers - templates, uploads, the pages'
    // index + CRUD and the KPIs the executive dashboard reads.
    [ApiController]
    [Route("api/umrah")]
    [AllowAnonymous]
    public class UmrahController : ControllerBase
    {
        private readonly IUmrahService _service;

        public UmrahController(IUmrahService service)
        {
            _service = service;
        }

        #region Pilgrims
        [HttpGet("pilgrims/template")]
        public IActionResult PilgrimsTemplate()
        {
            var bytes = ExcelTemplateWriter.Build(
                "نموذج المعتمرين - منصة العمرة",
                new[] { new ExcelTemplateSheetSpec { Definition = DepartmentTemplates.UmrahPilgrims, SheetName = "Data" } },
                new[]
                {
                    "• المعتمرون، من دخلوا المملكة ومن خرجوا ومن هم داخلها الآن، ونسبة الوصول ومتوسط الإقامة",
                    "• التأشيرات غير الصادرة والمرفوضة، المتغيبون، من تجاوزوا مدة البرنامج، نسبة الإناث والجنسيات",
                    "• الوكلاء والمجموعات ومتوسط حجم المجموعة ومدة البرنامج، الوصول البري والوفيات",
                    "• المعتمرون حسب الحالة والنوع والجنسية، والدخول والخروج شهرياً",
                    "",
                    "ملاحظات:",
                    "- هذا تقرير المعتمرين من منصة العمرة كما هو؛ يمكن رفع ملف حزمة المؤشرات مباشرة وسيُقرأ منه تبويب Data.",
                    "- الرفع يستبدل كل معتمري المجموعات الموجودة في الملف، فإعادة رفع نفس المجموعات تحدّث حالاتهم ولا تكررهم.",
                    "- الأعمدة الإلزامية: رقم المجموعة و رقم المعتمر في النظام و حالة المعتمر."
                });
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Umrah_Pilgrims_Template.xlsx");
        }

        [HttpPost("pilgrims/bulk-upload")]
        public async Task<IActionResult> UploadPilgrims(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("لم يتم اختيار أي ملف.");
            if (!ExcelCompatibility.IsSupportedExcelFile(file.FileName, file.ContentType))
                return BadRequest("الملفات المدعومة هي .xlsx و .xls فقط.");
            using var rawStream = file.OpenReadStream();
            using var stream = ExcelCompatibility.EnsureXlsxStream(rawStream);
            var result = await _service.BulkUploadPilgrimsAsync(stream);
            return result.Success ? Ok(result) : UnprocessableEntity(result);
        }

        [HttpGet("pilgrims/records")]
        public async Task<ActionResult<PagedResultDto<UmrahPilgrimDto>>> GetPilgrims(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null,
            [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
            => Ok(await _service.GetPilgrimsPagedAsync(page, pageSize, search, fromDate, toDate));

        [HttpGet("pilgrims/records/{id:int}")]
        public async Task<ActionResult<UmrahPilgrimDto>> GetPilgrim(int id)
        {
            var p = await _service.GetPilgrimAsync(id);
            return p == null ? NotFound() : Ok(p);
        }

        [HttpPost("pilgrims/records")]
        public async Task<IActionResult> CreatePilgrim([FromBody] UmrahPilgrimDto dto)
        {
            var result = await _service.CreatePilgrimAsync(dto);
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return CreatedAtAction(nameof(GetPilgrim), new { id = result.Item!.Id }, result.Item);
        }

        [HttpPut("pilgrims/records/{id:int}")]
        public async Task<IActionResult> UpdatePilgrim(int id, [FromBody] UmrahPilgrimDto dto)
        {
            var result = await _service.UpdatePilgrimAsync(id, dto);
            if (result.NotFound) return NotFound();
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return Ok(result.Item);
        }

        [HttpDelete("pilgrims/records/{id:int}")]
        public async Task<IActionResult> DeletePilgrim(int id)
            => await _service.DeletePilgrimAsync(id) ? NoContent() : NotFound();
        #endregion

        #region Vouchers
        [HttpGet("vouchers/template")]
        public IActionResult VouchersTemplate()
        {
            var bytes = ExcelTemplateWriter.Build(
                "نموذج الفواتير - منصة العمرة",
                new[] { new ExcelTemplateSheetSpec { Definition = DepartmentTemplates.UmrahVouchers, SheetName = "Data" } },
                new[]
                {
                    "• المبلغ الإجمالي، الفواتير، المعتمرون، المبلغ لكل معتمر، متوسط حجم المجموعة ومدة البرنامج",
                    "• رسوم التأشيرة، الفنادق، النقل، المرتجع لشركة العمرة ونسبته، والوكلاء",
                    "• التأمين، الخدمات الإلكترونية، الخدمات الأرضية، فنادق مكة والمدينة، والوكلاء الفرعيون",
                    "• المبلغ حسب البند والوكيل، وشهرياً",
                    "",
                    "ملاحظات:",
                    "- هذا تقرير الفواتير من منصة العمرة كما هو؛ يمكن رفع ملف حزمة المؤشرات مباشرة وسيُقرأ منه تبويب Data.",
                    "- رقم الفاتورة فريد: الرفع يستبدل الفواتير الموجودة في الملف ويضيف الجديدة، فإعادة الرفع لا تكرر البيانات.",
                    "- الأعمدة الإلزامية: رقم الفاتورة و عدد المعتمرين و تاريخ الاصدار و المبلغ الاجمالي."
                });
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Umrah_Vouchers_Template.xlsx");
        }

        [HttpPost("vouchers/bulk-upload")]
        public async Task<IActionResult> UploadVouchers(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("لم يتم اختيار أي ملف.");
            if (!ExcelCompatibility.IsSupportedExcelFile(file.FileName, file.ContentType))
                return BadRequest("الملفات المدعومة هي .xlsx و .xls فقط.");
            using var rawStream = file.OpenReadStream();
            using var stream = ExcelCompatibility.EnsureXlsxStream(rawStream);
            var result = await _service.BulkUploadVouchersAsync(stream);
            return result.Success ? Ok(result) : UnprocessableEntity(result);
        }

        [HttpGet("vouchers/records")]
        public async Task<ActionResult<PagedResultDto<UmrahVoucherDto>>> GetVouchers(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null,
            [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
            => Ok(await _service.GetVouchersPagedAsync(page, pageSize, search, fromDate, toDate));

        [HttpGet("vouchers/records/{id:int}")]
        public async Task<ActionResult<UmrahVoucherDto>> GetVoucher(int id)
        {
            var v = await _service.GetVoucherAsync(id);
            return v == null ? NotFound() : Ok(v);
        }

        [HttpPost("vouchers/records")]
        public async Task<IActionResult> CreateVoucher([FromBody] UmrahVoucherDto dto)
        {
            var result = await _service.CreateVoucherAsync(dto);
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return CreatedAtAction(nameof(GetVoucher), new { id = result.Item!.Id }, result.Item);
        }

        [HttpPut("vouchers/records/{id:int}")]
        public async Task<IActionResult> UpdateVoucher(int id, [FromBody] UmrahVoucherDto dto)
        {
            var result = await _service.UpdateVoucherAsync(id, dto);
            if (result.NotFound) return NotFound();
            if (!result.Success) return BadRequest(result.ToErrorBody());
            return Ok(result.Item);
        }

        [HttpDelete("vouchers/records/{id:int}")]
        public async Task<IActionResult> DeleteVoucher(int id)
            => await _service.DeleteVoucherAsync(id) ? NoContent() : NotFound();
        #endregion

        // Read by the executive dashboard: both workbooks' indicators.
        [HttpGet("kpis")]
        public async Task<ActionResult<UmrahKpisDto>> GetKpis() => Ok(await _service.GetKpisAsync());
    }
}
