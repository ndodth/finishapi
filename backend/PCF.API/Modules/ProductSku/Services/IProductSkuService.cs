#nullable enable
using PCF.API.Modules.ProductSku.Dtos;

namespace PCF.API.Modules.ProductSku.Services;

public interface IProductSkuService
{
    Task<PaginatedProductSkuResponseDto> GetAllProductSkusAsync(int page, int limit, string? keyword,List<string>? productType,string? productId,bool? isPurchasable,bool? isProducible, bool? isSellable);
    Task<ProductSkuDto?> GetProductSkuByIdAsync(string id);
    Task<ProductSkuDto> CreateProductSkuAsync(CreateProductSkuDto skuDto);
        Task<ProductSkuDto?> UpdateProductSkuAsync(string id, UpdateProductSkuDto skuDto);
    Task<bool> DeleteProductSkuAsync(string id);
    Task<List<ProductSkuDto>> GetAllProductSkusNoLimitAsync();
    Task<List<string>> GetProductSkuType();
}