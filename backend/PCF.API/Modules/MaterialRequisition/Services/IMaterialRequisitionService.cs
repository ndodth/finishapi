using PCF.API.Modules.MaterialRequisition.Dtos;

namespace PCF.API.Modules.MaterialRequisition.Services;

public interface IMaterialRequisitionService
{
    Task<List<MaterialRequisitionDto>> GetAllAsync();
    Task<MaterialRequisitionDto?> GetByIdAsync(string id);
    Task<List<MaterialRequisitionDto>> GetByProductionOrderIdAsync(string productionOrderId);
    Task<MaterialRequisitionDto> CreateAsync(CreateMaterialRequisitionDto dto, string? userId);
    Task<MaterialRequisitionDto> UpdateStatusAsync(string id, string status, string? userId);

    /// <summary>
    /// Find the best StockLot for a material requisition line with UOM conversion support
    /// </summary>
    Task<StockLotRecommendation?> FindBestStockLotAsync(
        string productSkuId, 
        string requiredUomId, 
        decimal requiredQuantity, 
        string? warehouseId = null,
        bool includeReject = false);

    /// <summary>
    /// Auto-suggest StockLots for Material Requisition creation
    /// </summary>
    Task<List<MaterialRequisitionSuggestion>> SuggestMaterialRequisitionAsync(
        string bomId, 
        decimal productionQuantity, 
        string? warehouseId = null);
}
