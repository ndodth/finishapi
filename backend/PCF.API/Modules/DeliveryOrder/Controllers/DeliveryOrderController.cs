using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.DeliveryOrder.Dtos;
using PCF.API.Modules.DeliveryOrder.Services;
using System.Security.Claims;

namespace PCF.API.Modules.DeliveryOrder.Controllers;

[ApiController]
[Route("api/delivery-orders")]
public class DeliveryOrderController : ControllerBase
{
    private readonly IDeliveryOrderService _deliveryOrderService;

    public DeliveryOrderController(IDeliveryOrderService deliveryOrderService)
    {
        _deliveryOrderService = deliveryOrderService;
    }

    /// <summary>
    /// ดึงรายการ Delivery Order ทั้งหมด
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? customerBranchId,
        [FromQuery] string? productionBatchId)
    {
        IEnumerable<DeliveryOrderDto> orders;

        if (!string.IsNullOrEmpty(status))
        {
            orders = await _deliveryOrderService.GetByStatusAsync(status);
        }
        else if (!string.IsNullOrEmpty(customerBranchId))
        {
            orders = await _deliveryOrderService.GetByCustomerBranchIdAsync(customerBranchId);
        }
        else if (!string.IsNullOrEmpty(productionBatchId))
        {
            orders = await _deliveryOrderService.GetByProductionBatchIdAsync(productionBatchId);
        }
        else
        {
            orders = await _deliveryOrderService.GetAllAsync();
        }

        return Ok(new { success = true, data = orders });
    }

    /// <summary>
    /// ดึง Delivery Order ตาม ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var order = await _deliveryOrderService.GetByIdAsync(id);
        if (order == null)
            return NotFound(new { success = false, message = "Delivery order not found" });

        return Ok(new { success = true, data = order });
    }

    /// <summary>
    /// สร้าง Delivery Order ใหม่
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDeliveryOrderDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (dto.Lines == null || dto.Lines.Count == 0)
        {
            return BadRequest(new { success = false, message = "At least one delivery line is required" });
        }

        var order = await _deliveryOrderService.CreateAsync(dto, userId);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, new { success = true, data = order });
    }

    /// <summary>
    /// อัปเดต Delivery Order
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateDeliveryOrderDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var order = await _deliveryOrderService.UpdateAsync(id, dto, userId);

        if (order == null)
            return NotFound(new { success = false, message = "Delivery order not found" });

        return Ok(new { success = true, data = order });
    }

    /// <summary>
    /// อัปเดตสถานะ Delivery Order
    /// </summary>
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateDeliveryOrderStatusDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var order = await _deliveryOrderService.UpdateStatusAsync(id, dto.Status, userId);

        if (order == null)
            return NotFound(new { success = false, message = "Delivery order not found" });

        return Ok(new { success = true, data = order });
    }

    /// <summary>
    /// ลบ Delivery Order
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var success = await _deliveryOrderService.DeleteAsync(id);
        if (!success)
            return NotFound(new { success = false, message = "Delivery order not found" });

        return Ok(new { success = true, message = "Delivery order deleted successfully" });
    }

    /// <summary>
    /// สร้าง Delivery Orders หลายสาขา พร้อมตัดสต็อก, สร้าง StockMove, และอัพเดท ProductionOrder/SalesOrder
    /// </summary>
    [HttpPost("multi-branch")]
    public async Task<IActionResult> CreateMultiBranch([FromBody] CreateMultiBranchDeliveryDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (dto.BranchDeliveries == null || dto.BranchDeliveries.Count == 0)
        {
            return BadRequest(new { success = false, message = "At least one branch delivery is required" });
        }

        // ตรวจสอบว่าทุกสาขามี lines
        foreach (var branch in dto.BranchDeliveries)
        {
            if (branch.Lines == null || branch.Lines.Count == 0)
            {
                return BadRequest(new { success = false, message = "Each branch must have at least one delivery line" });
            }
        }

        try
        {
            var result = await _deliveryOrderService.CreateMultiBranchDeliveryAsync(dto, userId);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}
