namespace PCF.API.Modules.MaterialRequisition.Services;

/// <summary>
/// Recommendation for StockLot selection with UOM conversion info
/// </summary>
public class StockLotRecommendation
{
    public string StockLotId { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;
    public string RequiredUomId { get; set; } = null!;
    public decimal RequiredQuantity { get; set; }
    public string StockLotUomId { get; set; } = null!;
    public decimal AvailableQuantity { get; set; }
    public decimal ConvertedQuantity { get; set; }
    public bool IsExactUomMatch { get; set; }
    public bool CanSupplyRequired { get; set; }
    public decimal? ConversionRatio { get; set; }
    public string? WarehouseId { get; set; }
}

/// <summary>
/// Material Requisition suggestion based on BOM
/// </summary>
public class MaterialRequisitionSuggestion
{
    public string BomLineId { get; set; } = null!;
    public string MaterialId { get; set; } = null!;
    public object MaterialName { get; set; } = null!; // MultiLangString
    public string RequiredUomId { get; set; } = null!;
    public decimal RequiredQuantity { get; set; }
    public decimal BaseQuantity { get; set; }
    public decimal? ScrapFactor { get; set; }
    public StockLotRecommendation? Recommendation { get; set; }
    public bool HasSufficientStock { get; set; }
}