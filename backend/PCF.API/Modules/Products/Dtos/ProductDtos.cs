using PCF.API.Models;
using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Modules.Products.Dtos;

public class ProductDto
{
    public string Id { get; set; } = null!;
    public string Code { get; set; } = null!;
    public MultiLangString Name { get; set; } = null!;
    public MultiLangString? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool Active { get; set; }
    public string? ProductType { get; set; }
}

public record CreateProductDto(
    string Code,
    MultiLangString Name,
    MultiLangString? Description,
    bool Active,
    string ProductType
);

public record UpdateProductDto(
    string Code,
    MultiLangString Name,
    MultiLangString? Description,
    bool Active,
    string ProductType
);

public class PaginatedProductResponseDto
{
    public List<ProductDto> Data { get; set; } = null!;
    public Pagination Pagination { get; set; } = null!;
    public bool Success { get; set; } = true;
}