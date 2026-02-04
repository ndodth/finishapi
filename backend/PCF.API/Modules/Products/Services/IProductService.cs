using PCF.API.Modules.Products.Dtos;

namespace PCF.API.Modules.Products.Services;

public interface IProductService
{
    Task<PaginatedProductResponseDto> GetAllProductsAsync(string? keyword,int limit, int page,string locale,string? productType);
    Task<ProductDto?> GetProductByIdAsync(string id);
    Task<ProductDto> CreateProductAsync(CreateProductDto dto);
    Task<ProductDto> UpdateProductAsync(string id, UpdateProductDto dto);
    Task DeleteProductAsync(string id);
    Task<List<string>> GetProductTypesAsync();
}
