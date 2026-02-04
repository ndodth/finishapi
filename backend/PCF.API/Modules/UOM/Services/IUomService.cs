using PCF.API.Modules.UOM.Dtos;

namespace PCF.API.Modules.UOM.Services;

public interface IUomService
{
    Task<List<UomDto>> GetAllUomsAsync();
    Task<UomDto?> GetUomByIdAsync(string id);
    Task<UomDto> CreateUomAsync(CreateUomDto dto);
    Task<UomDto> UpdateUomAsync(string id, UpdateUomDto dto);
    Task DeleteUomAsync(string id);
}
