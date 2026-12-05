using System;
using System.Threading.Tasks;
using NewFeature.Models;

namespace NewFeature.Services
{
    // Storage / Warehouse department (إدارة التخزين): AX's month-end inventory value lines - the
    // page's index + CRUD, the Excel upload, and the KPIs the executive dashboard reads.
    public interface IWarehouseService
    {
        Task<PagedResultDto<WarehouseStockLineDto>> GetStockLinesPagedAsync(int page, int pageSize, string? search, DateTime? fromDate, DateTime? toDate);
        Task<WarehouseStockLineDto?> GetStockLineAsync(int id);
        Task<CrudResult<WarehouseStockLineDto>> CreateStockLineAsync(WarehouseStockLineDto dto);
        Task<CrudResult<WarehouseStockLineDto>> UpdateStockLineAsync(int id, WarehouseStockLineDto dto);
        Task<bool> DeleteStockLineAsync(int id);

        Task<WarehouseKpisDto> GetWarehouseKpisAsync(DateTime? asOf = null);
        Task<ExcelImportResultDto> BulkUploadStockAsync(System.IO.Stream excelStream);
    }
}
