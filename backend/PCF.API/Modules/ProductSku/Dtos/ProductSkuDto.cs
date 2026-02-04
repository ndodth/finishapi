
using PCF.API.Models;
using System.Text.Json;

namespace PCF.API.Modules.ProductSku.Dtos;

public class ProductSkuDto
{
    public string Id { get; set; } = "";
    public string ProductId { get; set; } = "";
    public MultiLangString Name { get; set; } = new();
    public string SkuCode { get; set; } = "";
    public string Barcode { get; set; } = "";
    public string ProductType { get; set; } = "";
    public JsonDocument? VariantAttributes { get; set; }
    public string UomId { get; set; } = "";
    public bool IsPurchasable { get; set; }
    public bool IsProducible { get; set; }
    public bool IsSellable { get; set; }
    public bool IsStockable { get; set; }
    public decimal? StandardCost { get; set; }
    public decimal? SellingPrice { get; set; }
    public decimal? PurchasePrice { get; set; }
    public decimal? MinOrderQty { get; set; }
    public decimal? ReorderPoint { get; set; }
    public int ProductionLeadTime { get; set; }
    public int? ShelfLifeDays { get; set; }
    public bool Active { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public UomResDto Uom { get; set; } = null!;
    public ProductResDto Product { get; set; } = null!;
    public string? ImageUrl { get; set; }
    public MultiLangString? Description { get; set; }
}

public class UomResDto
{
    public string Id { get; set; } = "";
    public MultiLangString Name { get; set; } = new();
}

public class ProductResDto
{
    public string Id { get; set; } = "";
    public MultiLangString Name { get; set; } = new();
}
