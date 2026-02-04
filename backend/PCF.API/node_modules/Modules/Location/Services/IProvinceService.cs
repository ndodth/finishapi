using PCF.API.Modules.Location.Dtos;

namespace PCF.API.Modules.Location.Services;

public interface IProvinceService
{
    Task<IEnumerable<ProvinceDto>> GetAllAsync();
    Task<ProvinceDto?> GetByIdAsync(int id);
    Task<ProvinceDto> CreateAsync(CreateProvinceDto dto);
    Task<bool> UpdateAsync(int id, UpdateProvinceDto dto);
    Task<bool> DeleteAsync(int id);
}
