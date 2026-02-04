using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Production.Dtos;
using PCF.API.Modules.Production.Services;
using System.Security.Claims;

namespace PCF.API.Modules.Production.Controllers;

[ApiController]
[Route("api/production-orders")]
public class ProductionOrderController : ControllerBase
{
    private readonly IProductionOrderService _productionOrderService;

    public ProductionOrderController(IProductionOrderService productionOrderService)
    {
        _productionOrderService = productionOrderService;
    }

    /// <summary>
    /// ดึงรายการ Production Order ทั้งหมด
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] string? orderId, [FromQuery] string? productionLineId)
    {
        IEnumerable<ProductionOrderDto> orders;

        if (!string.IsNullOrEmpty(status))
        {
            orders = await _productionOrderService.GetByStatusAsync(status);
        }
        else if (!string.IsNullOrEmpty(orderId))
        {
            orders = await _productionOrderService.GetByOrderIdAsync(orderId);
        }
        else if (!string.IsNullOrEmpty(productionLineId))
        {
            orders = await _productionOrderService.GetByProductionLineIdAsync(productionLineId);
        }
        else
        {
            orders = await _productionOrderService.GetAllAsync();
        }

        return Ok(new { success = true, data = orders });
    }

    /// <summary>
    /// ดึง Production Order ตาม ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var order = await _productionOrderService.GetByIdAsync(id);
        if (order == null)
            return NotFound(new { success = false, message = "Production order not found" });

        return Ok(new { success = true, data = order });
    }

    /// <summary>
    /// ตรวจสอบว่ามี Production Order สำหรับ Order และ ProductSku นี้แล้วหรือยัง
    /// </summary>
    [HttpGet("check")]
    public async Task<IActionResult> CheckExisting([FromQuery] string orderId, [FromQuery] string productSkuId)
    {
        if (string.IsNullOrEmpty(orderId) || string.IsNullOrEmpty(productSkuId))
            return BadRequest(new { success = false, message = "orderId and productSkuId are required" });

        var existingOrder = await _productionOrderService.GetExistingOrderAsync(orderId, productSkuId);
        
        return Ok(new { 
            success = true, 
            exists = existingOrder != null,
            data = existingOrder 
        });
    }

    /// <summary>
    /// สร้าง Production Order ใหม่
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductionOrderDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // ตรวจสอบว่ามี Production Order สำหรับ Order และ ProductSku นี้แล้วหรือยัง
        var existingOrder = await _productionOrderService.GetExistingOrderAsync(dto.OrderId, dto.ProductSkuId);
        if (existingOrder != null)
        {
            return Conflict(new { 
                success = false, 
                message = "Production order for this order and product SKU already exists",
                data = existingOrder 
            });
        }

        var order = await _productionOrderService.CreateAsync(dto, userId);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, new { success = true, data = order });
    }

    /// <summary>
    /// อัปเดต Production Order
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateProductionOrderDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var order = await _productionOrderService.UpdateAsync(id, dto, userId);
        
        if (order == null)
            return NotFound(new { success = false, message = "Production order not found" });

        return Ok(new { success = true, data = order });
    }

    /// <summary>
    /// อัปเดตสถานะ Production Order
    /// </summary>
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateProductionOrderStatusDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var order = await _productionOrderService.UpdateStatusAsync(id, dto.Status, userId);
        
        if (order == null)
            return NotFound(new { success = false, message = "Production order not found" });

        return Ok(new { success = true, data = order });
    }

    /// <summary>
    /// ลบ Production Order
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var success = await _productionOrderService.DeleteAsync(id);
        if (!success)
            return NotFound(new { success = false, message = "Production order not found" });

        return Ok(new { success = true, message = "Production order deleted successfully" });
    }
}
