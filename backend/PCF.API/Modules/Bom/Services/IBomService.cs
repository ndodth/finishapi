using PCF.API.Modules.Bom.Dto;

namespace PCF.API.Modules.Bom.Services;

public interface IBomService
{
    Task<GetBomByProductSkuIdDto> GetBomByProductSkuIdAsync(string productSkuId,string status);
    Task SaveBomAsync(SaveBomDto dto, string userId);
}
