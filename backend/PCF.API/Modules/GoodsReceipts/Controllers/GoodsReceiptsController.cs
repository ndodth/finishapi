using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.GoodsReceipts.Dtos;
using PCF.API.Modules.GoodsReceipts.Services;

namespace PCF.API.Modules.GoodsReceipts.Controllers;

[ApiController]
[Route("api/goods-receipts")]
public class GoodsReceiptsController : ControllerBase
{
    private readonly IGoodsReceiptService _service;

    public GoodsReceiptsController(IGoodsReceiptService service)
    {
        _service = service;
    }

    // GET api/goods-receipts/by-date?date=2025-12-01
    [HttpGet("by-date")]
    public async Task<IActionResult> GetOrCreateByDate([FromQuery] DateTime date)
    {
        var result = await _service.GetOrCreateByDateAsync(date);

        return Ok(new
        {
            success = true,
            count = result.Count,
            data = result
        });
    }

    [HttpPost("receive")]
    public async Task<IActionResult> UpsertReceive([FromBody] GoodsReceiptUpsertReceiveRequest req)
    {
        var dto = await _service.UpsertReceiveAsync(req);
        return Ok(new { success = true, data = dto });
    }
}
