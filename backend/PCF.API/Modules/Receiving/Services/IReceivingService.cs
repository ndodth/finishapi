using PCF.API.Modules.Receiving.Dtos;

namespace PCF.API.Modules.Receiving.Services;

public interface IReceivingService
{
    Task<List<DailyReceivingRowDto>> GetDailyReceivingSummaryAsync(DailyReceivingFilterDto filter);
}
