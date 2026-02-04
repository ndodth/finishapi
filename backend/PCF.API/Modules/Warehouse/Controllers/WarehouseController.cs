using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Warehouse.Dtos;
using PCF.API.Modules.Warehouse.Services;

namespace PCF.API.Modules.Warehouse.Controllers;

[ApiController]
[Route("api/warehouse")]

public class WarehouseController : ControllerBase
{
    private readonly IWarehouseService _warehouseService;

    public WarehouseController(IWarehouseService warehouseService)
    {
        _warehouseService = warehouseService;
    }

    /// <summary>
    /// Get all active warehouses
    /// </summary>
    /// <returns>List of warehouses</returns>
    [HttpGet]
    public async Task<ActionResult<GetAllWarehousesResponse>> GetAll()
    {
        var result = await _warehouseService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Create a new warehouse
    /// </summary>
    /// <param name="request">Warehouse creation request</param>
    /// <returns>Created warehouse</returns>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWarehouseRequest request)
    {
        var warehouse = await _warehouseService.CreateAsync(request);
        return Ok(new { success = true, warehouse });
    }

    /// <summary>
    /// Update an existing warehouse
    /// </summary>
    /// <param name="id">Warehouse ID</param>
    /// <param name="request">Warehouse update request</param>
    /// <returns>Updated warehouse</returns>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateWarehouseRequest request)
    {
        try
        {
            var warehouse = await _warehouseService.UpdateAsync(id, request);
            return Ok(new { success = true, warehouse });
        }
        catch (Exception ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Delete a warehouse (soft delete)
    /// </summary>
    /// <param name="id">Warehouse ID</param>
    /// <returns>Success result</returns>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try
        {
            await _warehouseService.DeleteAsync(id);
            return Ok(new { success = true });
        }
        catch (Exception ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }
}
