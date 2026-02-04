using PCF.API.Modules.DeliveryRound.Dtos;

namespace PCF.API.Modules.DeliveryRound.Services;

public interface IDeliveryRoundService
{
    Task<List<DeliveryRoundDto>> GetAllAsync();
    Task<DeliveryRoundDto?> GetByIdAsync(string id);
    Task<DeliveryRoundDto> CreateAsync(DeliveryRoundDto dto);
    Task<DeliveryRoundDto?> UpdateAsync(string id, DeliveryRoundDto dto);
    Task<bool> DeleteAsync(string id);
}
