using PCF.API.Modules.ProductionBatch.Dtos;

namespace PCF.API.Modules.ProductionBatch.Services;

public interface IProductionBatchService
{
    Task<List<ProductionBatchDto>> GetAllAsync();
    Task<ProductionBatchDto?> GetByIdAsync(string id);
    Task<List<ProductionBatchDto>> GetByProductionOrderIdAsync(string productionOrderId);
    Task<ProductionBatchDto> CreateAsync(CreateProductionBatchDto dto, string? userId);
    Task<ProductionBatchDto> UpdateQCQuantitiesAsync(string batchId, UpdateProductionBatchQCDto dto, string? userId);
}
