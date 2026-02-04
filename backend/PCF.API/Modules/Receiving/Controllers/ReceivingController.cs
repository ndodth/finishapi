using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Receiving.Dtos;
using PCF.API.Modules.Receiving.Services;

namespace PCF.API.Modules.Receiving.Controllers;

[ApiController]
[Route("api/Receiving")]
public class ReceivingController : ControllerBase
{
    private readonly IReceivingService _receivingService;

    public ReceivingController(IReceivingService receivingService)
    {
        _receivingService = receivingService;
    }

    /// <summary>
    /// สรุปยอดสินค้าที่ต้องรับตามใบสั่งซื้อ (Purchase Orders) แบบรายวัน
    /// </summary>
    /// <example>
    /// GET api/receiving/daily-summary?fromDate=2025-12-01&toDate=2025-12-03
    /// </example>
    [HttpGet("daily-summary")]
    public async Task<IActionResult> GetDailySummary(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? supplierId,
        [FromQuery] string? warehouseId,
        [FromQuery] string? status
    )
    {
        var filter = new DailyReceivingFilterDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            SupplierId = supplierId,
            WarehouseId = warehouseId,
            Status = status
        };

        var result = await _receivingService.GetDailyReceivingSummaryAsync(filter);

        return Ok(new
        {
            Success = true,
            Count = result.Count,
            Data = result
        });
    }
}
