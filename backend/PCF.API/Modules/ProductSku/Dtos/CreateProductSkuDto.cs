
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using PCF.API.Models;

namespace PCF.API.Modules.ProductSku.Dtos;

public class CreateProductSkuDto
{
    public string? Description { get; set; }
    public IFormFile? Image { get; set; }
    [Required]
    public string ProductId { get; set; } = "";

    public required string Name { get; set; }

    [Required]
    [StringLength(64)]
    public string SkuCode { get; set; } = "";

    [Required]
    [StringLength(64)]
    public string Barcode { get; set; } = "";

    [StringLength(64)]
    public string ProductType { get; set; } = "FINISHED_GOOD";

    public JsonDocument? VariantAttributes { get; set; }

    [Required]
    public string UomId { get; set; } = "";

    public bool IsPurchasable { get; set; } = false;
    public bool IsProducible { get; set; } = false;
    public bool IsSellable { get; set; } = false;
    public bool IsStockable { get; set; } = false;

    public decimal? StandardCost { get; set; }
    public decimal? SellingPrice { get; set; }
    public decimal? PurchasePrice { get; set; }
    public decimal? MinOrderQty { get; set; }
    public decimal? ReorderPoint { get; set; }
    public int ProductionLeadTime { get; set; } = 0;
    public int? ShelfLifeDays { get; set; }
    public bool Active { get; set; } = true;
}
