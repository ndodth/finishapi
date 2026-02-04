using PCF.API.Modules.Supplier.Dtos;

namespace PCF.API.Modules.Supplier.Services;

public interface ISupplierService
{
    Task<string> CreateSupplierAsync(CreateSupplierDto dto, string? createdBy);
    Task UpdateSupplierAsync(string id, UpdateSupplierDto dto, string? updatedBy);
    Task DeleteSupplierAsync(string id, string? deletedBy);
    Task<SupplierDto?> GetSupplierByIdAsync(string id, bool includeProducts);
    Task<List<SupplierDto>> GetAllSuppliersAsync(bool? activeOnly);
    Task<PagedResult<SupplierDto>> GetSuppliersPagedAsync(int pageNumber, int pageSize, string? searchTerm, bool? activeOnly,string lang);
    Task CreateSupplierProductAsync(CreateSupplierProductDto dto, string? createdBy);
    Task CreateSupplierProductsBatchAsync(CreateSupplierProductsBatchDto dto, string? createdBy);

    Task<PagingSupplierProductResDto> GetSupplierProductsBySupplierIdAsync(
        string supplierId, bool activeOnly, string? keyword, int? limit, int page = 1,
        string lang = "th"
    );

    Task<SupplierProductDto?> GetSupplierProductByIdAsync(string id);
    Task UpdateSupplierProductAsync(string id, UpdateSupplierProductDto dto, string? updatedBy);
    Task DeleteSupplierProductAsync(string id, string? deletedBy);
    
    /// <summary>
    /// ตรวจสอบว่า product SKUs มี supplier ผูกอยู่หรือไม่
    /// </summary>
    Task<SupplierProductCheckResultDto> CheckSupplierProductsAsync(List<string> productSkuIds);

    Task<List<SupplierProductDto>> GetSupplierProductsByProductSkuIdAsync(string productSkuId);
}
