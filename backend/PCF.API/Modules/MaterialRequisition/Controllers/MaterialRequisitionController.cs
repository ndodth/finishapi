using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.MaterialRequisition.Dtos;
using PCF.API.Modules.MaterialRequisition.Services;
using System.Security.Claims;

namespace PCF.API.Modules.MaterialRequisition.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MaterialRequisitionController : ControllerBase
{
    private readonly IMaterialRequisitionService _service;

    public MaterialRequisitionController(IMaterialRequisitionService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<MaterialRequisitionDto>>> GetAll()
    {
        try
        {
            var result = await _service.GetAllAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MaterialRequisitionDto>> GetById(string id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result == null)
            {
                return NotFound(new { success = false, message = "Material Requisition not found" });
            }
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet("production-order/{productionOrderId}")]
    public async Task<ActionResult<List<MaterialRequisitionDto>>> GetByProductionOrderId(string productionOrderId)
    {
        try
        {
            var result = await _service.GetByProductionOrderIdAsync(productionOrderId);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<ActionResult<MaterialRequisitionDto>> Create([FromBody] CreateMaterialRequisitionDto dto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var result = await _service.CreateAsync(dto, userId);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPatch("{id}/status")]
    public async Task<ActionResult<MaterialRequisitionDto>> UpdateStatus(
        string id, 
        [FromBody] UpdateStatusDto dto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var result = await _service.UpdateStatusAsync(id, dto.Status, userId);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Get material requisition suggestions based on BOM
    /// </summary>
    [HttpGet("suggest")]
    public async Task<ActionResult> SuggestMaterialRequisition(
        [FromQuery] string bomId,
        [FromQuery] decimal productionQuantity,
        [FromQuery] string? warehouseId = null)
    {
        try
        {
            var suggestions = await _service.SuggestMaterialRequisitionAsync(bomId, productionQuantity, warehouseId);
            return Ok(new { success = true, data = suggestions });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Find the best StockLot for a material with UOM conversion
    /// </summary>
    [HttpGet("stocklot-recommendation")]
    public async Task<ActionResult> GetStockLotRecommendation(
        [FromQuery] string productSkuId,
        [FromQuery] string requiredUomId,
        [FromQuery] decimal requiredQuantity,
        [FromQuery] string? warehouseId = null)
    {
        try
        {
            var recommendation = await _service.FindBestStockLotAsync(
                productSkuId, 
                requiredUomId, 
                requiredQuantity, 
                warehouseId);

            if (recommendation == null)
            {
                return NotFound(new { success = false, message = "No suitable StockLot found" });
            }

            return Ok(new { success = true, data = recommendation });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}

public class UpdateStatusDto
{
    public string Status { get; set; } = null!;
}
