using PCF.API.Modules.Region.Dtos;

namespace PCF.API.Modules.Region.Services;

public interface IRegionService
{
    Task<List<RegionDto>> GetAllAsync();
    Task<RegionDto?> GetByIdAsync(string id);
    Task<RegionDto> CreateAsync(RegionDto dto);
    Task<RegionDto?> UpdateAsync(string id, RegionDto dto);
    Task<bool> DeleteAsync(string id);
}
