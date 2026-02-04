using PCF.API.Modules.Location.Dtos;

namespace PCF.API.Modules.Location.Services;

public interface IDistrictService
{
    Task<IEnumerable<DistrictDto>> GetAllAsync();
    Task<IEnumerable<DistrictDto>> GetByProvinceIdAsync(int provinceId);
    Task<DistrictDto?> GetByIdAsync(int id);
    Task<DistrictDto> CreateAsync(CreateDistrictDto dto);
    Task<DistrictDto?> UpdateAsync(int id, UpdateDistrictDto dto);
    Task<bool> DeleteAsync(int id);
}
