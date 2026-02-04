using PCF.API.Modules.Dashboard.Dtos;

namespace PCF.API.Modules.Dashboard.Services;

public interface IDashboardService
{
    Task<DashboardOverviewResponse> GetOverviewAsync(
        string date,
        int days,
        int take,
        int top,
        string lang,
        CancellationToken ct);
}
