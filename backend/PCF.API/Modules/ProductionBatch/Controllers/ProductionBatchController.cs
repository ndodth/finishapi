using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PCF.API.Modules.ProductionBatch.Dtos;
using PCF.API.Modules.ProductionBatch.Services;

namespace PCF.API.Modules.ProductionBatch.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductionBatchController : ControllerBase
{
    private readonly IProductionBatchService _batchService;

    public ProductionBatchController(IProductionBatchService batchService)
    {
        _batchService = batchService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var batches = await _batchService.GetAllAsync();
            return Ok(new { success = true, data = batches });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        try
        {
            var batch = await _batchService.GetByIdAsync(id);
            if (batch == null)
            {
                return NotFound(new { success = false, message = "Production batch not found" });
            }
            return Ok(new { success = true, data = batch });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet("production-order/{productionOrderId}")]
    public async Task<IActionResult> GetByProductionOrderId(string productionOrderId)
    {
        try
        {
            var batches = await _batchService.GetByProductionOrderIdAsync(productionOrderId);
            return Ok(new { success = true, data = batches });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductionBatchDto dto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var batch = await _batchService.CreateAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = batch.Id }, new { success = true, data = batch });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPut("{id}/qc")]
    public async Task<IActionResult> UpdateQCQuantities(string id, [FromBody] UpdateProductionBatchQCDto dto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var batch = await _batchService.UpdateQCQuantitiesAsync(id, dto, userId);
            return Ok(new { success = true, data = batch });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }
}
