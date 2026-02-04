using PCF.API.Modules.Location.Dtos;

namespace PCF.API.Modules.Location.Services;

public interface IGeographyService
{
    Task<IEnumerable<GeographyDto>> GetAllAsync();
    Task<GeographyDto?> GetByIdAsync(int id);
    Task<GeographyDto> CreateAsync(CreateGeographyDto dto);
    Task<bool> UpdateAsync(int id, UpdateGeographyDto dto);
    Task<bool> DeleteAsync(int id);
}
