using PCF.API.Modules.Warehouse.Dtos;

namespace PCF.API.Modules.Warehouse.Services;

public interface IWarehouseService
{
    Task<GetAllWarehousesResponse> GetAllAsync();
    Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request);
    Task<WarehouseDto> UpdateAsync(string id, UpdateWarehouseRequest request);
    Task DeleteAsync(string id);
}
