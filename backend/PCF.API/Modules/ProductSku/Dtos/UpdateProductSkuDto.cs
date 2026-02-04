
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using PCF.API.Models;

namespace PCF.API.Modules.ProductSku.Dtos;

public class UpdateProductSkuDto
{
    public IFormFile? Image { get; set; }
    public string? Name { get; set; }

    [StringLength(64)]
    public string? SkuCode { get; set; }

    [StringLength(64)]
    public string? Barcode { get; set; }

    [StringLength(64)]
    public string? ProductType { get; set; }

    public JsonDocument? VariantAttributes { get; set; }

    public string? UomId { get; set; }

    public bool? IsPurchasable { get; set; }
    public bool? IsProducible { get; set; }
    public bool? IsSellable { get; set; }
    public bool? IsStockable { get; set; }

    public decimal? StandardCost { get; set; }
    public decimal? SellingPrice { get; set; }
    public decimal? PurchasePrice { get; set; }
    public decimal? MinOrderQty { get; set; }
    public decimal? ReorderPoint { get; set; }
    public int? ProductionLeadTime { get; set; }
    public int? ShelfLifeDays { get; set; }
    public bool? Active { get; set; }
    public bool DeleteImage { get; set; } = false;
    public string? Description { get; set; }
}
