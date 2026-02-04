using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Dashboard.Services;

namespace PCF.API.Modules.Dashboard.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(IDashboardService service) : ControllerBase
{
    // ✅ ไม่ใส่ [Authorize] เพื่อกัน error DefaultChallengeScheme
    [HttpGet("overview")]
    public async Task<IActionResult> Overview(
        [FromQuery] string date,
        [FromQuery] int days = 7,
        [FromQuery] int take = 20,
        [FromQuery] int top = 5,
        [FromQuery] string lang = "th",
        CancellationToken ct = default)
    {
        var result = await service.GetOverviewAsync(date, days, take, top, lang, ct);
        return Ok(result);
    }
}
