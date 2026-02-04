using PCF.API.Models;
using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Modules.ProductSkuUom.Dto;

public class ProductSkuUomDto
{
    public required string Id { get; set; } 
    public required MultiLangString Name { get; set; }
    public required string Code { get; set; }
    public decimal RatioToBase { get; set; }
    public string? Note { get; set; }
    public bool IsBaseUom { get; set; } = false;
    public bool IsDefaultSell { get; set; } = false;
}

public class UpdateProductSkuUomDto
{
    public required string Id { get; set; } 
    public required string Code { get; set; }
    public decimal RatioToBase { get; set; }
    public string? Note { get; set; }
    public bool IsBaseUom { get; set; } = false;
    public bool IsDefaultSell { get; set; } = false;
}

/// <summary>
/// Row สำหรับ GET /api/product-sku-uom (รายการ mapping ระหว่าง ProductSku และ UOM)
/// </summary>
public class ProductSkuUomRowDto
{
    public required string Id { get; set; }

    public required string ProductSkuId { get; set; }
    public required MultiLangString ProductSkuName { get; set; }

    public required string UomId { get; set; }
    public required MultiLangString UomName { get; set; }
    public required string UomCode { get; set; }

    public decimal RatioToBase { get; set; }
    public bool IsBaseUom { get; set; }
    public bool IsDefaultSell { get; set; }
    public string? Note { get; set; }

    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
}

public class PaginatedProductSkuUomResponseDto
{
    public List<ProductSkuUomRowDto> Data { get; set; } = new();
    public Pagination Pagination { get; set; } = new();
    public bool Success { get; set; } = true;
}
