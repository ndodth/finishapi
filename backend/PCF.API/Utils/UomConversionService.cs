using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;

namespace PCF.API.Utils;

public interface IUomConversionService
{
    /// <summary>
    /// Convert quantity from one UOM to another for a specific ProductSku
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="fromUomId">Source UOM ID</param>
    /// <param name="toUomId">Target UOM ID</param>
    /// <param name="quantity">Quantity to convert</param>
    /// <returns>Converted quantity, or null if conversion not possible</returns>
    Task<decimal?> ConvertQuantityAsync(string productSkuId, string fromUomId, string toUomId, decimal quantity);

    /// <summary>
    /// Get the base UOM for a ProductSku
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <returns>Base UOM ID, or null if not found</returns>
    Task<string?> GetBaseUomAsync(string productSkuId);

    /// <summary>
    /// Convert quantity to base UOM
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="fromUomId">Source UOM ID</param>
    /// <param name="quantity">Quantity to convert</param>
    /// <returns>Quantity in base UOM, or null if conversion not possible</returns>
    Task<decimal?> ConvertToBaseAsync(string productSkuId, string fromUomId, decimal quantity);

    /// <summary>
    /// Convert quantity from base UOM to target UOM
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="toUomId">Target UOM ID</param>
    /// <param name="baseQuantity">Quantity in base UOM</param>
    /// <returns>Converted quantity, or null if conversion not possible</returns>
    Task<decimal?> ConvertFromBaseAsync(string productSkuId, string toUomId, decimal baseQuantity);

    /// <summary>
    /// Check if UOM conversion is available for a ProductSku
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="fromUomId">Source UOM ID</param>
    /// <param name="toUomId">Target UOM ID</param>
    /// <returns>True if conversion is possible</returns>
    Task<bool> IsConversionAvailableAsync(string productSkuId, string fromUomId, string toUomId);

    /// <summary>
    /// Find the best matching StockLot for a material requisition
    /// Prefers exact UOM match, but can suggest conversion if needed
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="requiredUomId">Required UOM ID from BOM/Material Requisition</param>
    /// <param name="requiredQuantity">Required quantity</param>
    /// <param name="warehouseId">Warehouse ID (optional filter)</param>
    /// <returns>List of matching StockLots with conversion info</returns>
    Task<List<StockLotConversionResult>> FindCompatibleStockLotsAsync(
        string productSkuId, 
        string requiredUomId, 
        decimal requiredQuantity, 
        string? warehouseId = null,
        bool includeReject = false);
}

public class UomConversionService : IUomConversionService
{
    private readonly PCFDbContext _context;

    public UomConversionService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<decimal?> ConvertQuantityAsync(string productSkuId, string fromUomId, string toUomId, decimal quantity)
    {
        // If same UOM, no conversion needed
        if (fromUomId == toUomId)
            return quantity;

        // Get UOM configurations for this product
        var uomConfigs = await GetProductUomConfigsAsync(productSkuId);
        if (!uomConfigs.Any())
            return null;

        var fromConfig = uomConfigs.FirstOrDefault(u => u.UomId == fromUomId);
        var toConfig = uomConfigs.FirstOrDefault(u => u.UomId == toUomId);

        if (fromConfig == null || toConfig == null)
            return null;

        // Convert to base units first, then to target UOM
        // Formula: baseQuantity = quantity * fromRatio
        // targetQuantity = baseQuantity / toRatio
        var baseQuantity = quantity * fromConfig.RatioToBase;
        var convertedQuantity = baseQuantity / toConfig.RatioToBase;

        return convertedQuantity;
    }

    public async Task<string?> GetBaseUomAsync(string productSkuId)
    {
        var baseUom = await _context.ProductSkuUoms
            .Where(u => u.ProductSkuId == productSkuId && (u.IsBaseUom == true))
            .Select(u => u.UomId)
            .FirstOrDefaultAsync();

        return baseUom;
    }

    public async Task<decimal?> ConvertToBaseAsync(string productSkuId, string fromUomId, decimal quantity)
    {
        var baseUomId = await GetBaseUomAsync(productSkuId);
        if (baseUomId == null)
            return null;

        return await ConvertQuantityAsync(productSkuId, fromUomId, baseUomId, quantity);
    }

    public async Task<decimal?> ConvertFromBaseAsync(string productSkuId, string toUomId, decimal baseQuantity)
    {
        var baseUomId = await GetBaseUomAsync(productSkuId);
        if (baseUomId == null)
            return null;

        return await ConvertQuantityAsync(productSkuId, baseUomId, toUomId, baseQuantity);
    }

    public async Task<bool> IsConversionAvailableAsync(string productSkuId, string fromUomId, string toUomId)
    {
        if (fromUomId == toUomId)
            return true;

        var uomConfigs = await GetProductUomConfigsAsync(productSkuId);
        var fromExists = uomConfigs.Any(u => u.UomId == fromUomId);
        var toExists = uomConfigs.Any(u => u.UomId == toUomId);

        return fromExists && toExists;
    }

    private async Task<List<ProductSkuUom>> GetProductUomConfigsAsync(string productSkuId)
    {
        var now = DateTime.UtcNow;
        
        return await _context.ProductSkuUoms
            .Where(u => u.ProductSkuId == productSkuId 
                && u.EffectiveFrom <= now 
                && (u.EffectiveTo == null || u.EffectiveTo > now))
            .ToListAsync();
    }

    /// <summary>
    /// Find the best matching StockLot for a material requisition
    /// Prefers exact UOM match, but can suggest conversion if needed
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="requiredUomId">Required UOM ID from BOM/Material Requisition</param>
    /// <param name="requiredQuantity">Required quantity</param>
    /// <param name="warehouseId">Warehouse ID (optional filter)</param>
    /// <returns>List of matching StockLots with conversion info</returns>
    public async Task<List<StockLotConversionResult>> FindCompatibleStockLotsAsync(
        string productSkuId, 
        string requiredUomId, 
        decimal requiredQuantity, 
        string? warehouseId = null,
        bool includeReject = false)
    {
        var results = new List<StockLotConversionResult>();

        // Get available stock lots
        var stockLotsQuery = _context.StockLots
            .Where(s => s.ProductSkuId == productSkuId 
                && s.Quantity > 0);

        if (includeReject)
        {
             // Include ACTIVE, AVAILABLE, OR REJECT
             stockLotsQuery = stockLotsQuery.Where(s => (s.Status == "ACTIVE" || s.Status == "AVAILABLE" || s.IsReject == true));
        }
        else
        {
             // Normal behavior
             stockLotsQuery = stockLotsQuery.Where(s => (s.Status == "ACTIVE" || s.Status == "AVAILABLE"));
        }

        if (!string.IsNullOrEmpty(warehouseId))
        {
            stockLotsQuery = stockLotsQuery.Where(s => s.WarehouseId == warehouseId);
        }

        var stockLots = await stockLotsQuery.ToListAsync();

        foreach (var stockLot in stockLots)
        {
            var conversionResult = new StockLotConversionResult
            {
                StockLot = stockLot,
                RequiredUomId = requiredUomId,
                RequiredQuantity = requiredQuantity
            };

            if (stockLot.UomId == requiredUomId)
            {
                // Exact UOM match - no conversion needed
                conversionResult.IsExactMatch = true;
                conversionResult.ConvertedQuantity = requiredQuantity;
                conversionResult.AvailableQuantity = stockLot.Quantity;
                conversionResult.CanSupply = stockLot.Quantity >= requiredQuantity;
            }
            else
            {
                // Need UOM conversion
                var convertedQuantity = await ConvertQuantityAsync(productSkuId, requiredUomId, stockLot.UomId, requiredQuantity);
                if (convertedQuantity.HasValue)
                {
                    conversionResult.IsExactMatch = false;
                    conversionResult.ConvertedQuantity = convertedQuantity.Value;
                    conversionResult.AvailableQuantity = stockLot.Quantity;
                    conversionResult.CanSupply = stockLot.Quantity >= convertedQuantity.Value;
                    conversionResult.ConversionRatio = convertedQuantity.Value / requiredQuantity;
                }
                else
                {
                    // Conversion not possible
                    continue;
                }
            }

            results.Add(conversionResult);
        }

        // Sort by preference: exact match first, then by availability
        return results
            .OrderByDescending(r => r.IsExactMatch)
            .ThenByDescending(r => r.CanSupply)
            .ThenByDescending(r => r.AvailableQuantity)
            .ToList();
    }
}

/// <summary>
/// Result of StockLot conversion analysis
/// </summary>
public class StockLotConversionResult
{
    public StockLot StockLot { get; set; } = null!;
    public string RequiredUomId { get; set; } = null!;
    public decimal RequiredQuantity { get; set; }
    public bool IsExactMatch { get; set; }
    public decimal ConvertedQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public bool CanSupply { get; set; }
    public decimal? ConversionRatio { get; set; }
}