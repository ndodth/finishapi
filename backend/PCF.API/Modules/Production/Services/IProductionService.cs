using PCF.API.Modules.Production.Dtos;

namespace PCF.API.Modules.Production.Services;

public interface IProductionService
{
    Task<IEnumerable<ProductionDto>> GetAllAsync();
    Task<ProductionDto?> GetByIdAsync(int id);
    Task<IEnumerable<ProductionDto>> GetByBatchNoAsync(string batchNo);
    Task<ProductionDto> CreateAsync(CreateProductionDto dto);
    Task<ProductionDto?> UpdateAsync(int id, UpdateProductionDto dto);
    Task<bool> DeleteAsync(int id);
    Task<ProductionDto?> UpdateStatusAsync(int id, string status);
}
