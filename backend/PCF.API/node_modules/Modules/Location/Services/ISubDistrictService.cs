using PCF.API.Modules.Location.Dtos;

namespace PCF.API.Modules.Location.Services;

public interface ISubDistrictService
{
    Task<IEnumerable<SubDistrictDto>> GetAllAsync();
    Task<IEnumerable<SubDistrictDto>> GetByDistrictIdAsync(int districtId);
    Task<SubDistrictDto?> GetByIdAsync(int id);
    Task<SubDistrictDto> CreateAsync(CreateSubDistrictDto dto);
    Task<SubDistrictDto?> UpdateAsync(int id, UpdateSubDistrictDto dto);
    Task<bool> DeleteAsync(int id);
}
