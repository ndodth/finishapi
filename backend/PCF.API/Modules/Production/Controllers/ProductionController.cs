using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Production.Dtos;
using PCF.API.Modules.Production.Services;

namespace PCF.API.Modules.Production.Controllers;

[ApiController]
[Route("api/productions")]
public class ProductionController : ControllerBase
{
    private readonly IProductionService _productionService;

    public ProductionController(IProductionService productionService)
    {
        _productionService = productionService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var productions = await _productionService.GetAllAsync();
        return Ok(new { success = true, data = productions });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var production = await _productionService.GetByIdAsync(id);
        if (production == null)
            return NotFound(new { success = false, message = "Production not found" });

        return Ok(new { success = true, data = production });
    }

    [HttpGet("batch/{batchNo}")]
    public async Task<IActionResult> GetByBatchNo(string batchNo)
    {
        var productions = await _productionService.GetByBatchNoAsync(batchNo);
        return Ok(new { success = true, data = productions });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductionDto dto)
    {
        var production = await _productionService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = production.Id }, new { success = true, data = production });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductionDto dto)
    {
        var production = await _productionService.UpdateAsync(id, dto);
        if (production == null)
            return NotFound(new { success = false, message = "Production not found" });

        return Ok(new { success = true, data = production });
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusDto dto)
    {
        var production = await _productionService.UpdateStatusAsync(id, dto.Status);
        if (production == null)
            return NotFound(new { success = false, message = "Production not found" });

        return Ok(new { success = true, data = production });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var success = await _productionService.DeleteAsync(id);
        if (!success)
            return NotFound(new { success = false, message = "Production not found" });

        return Ok(new { success = true, message = "Production deleted successfully" });
    }
}

public class UpdateStatusDto
{
    public string Status { get; set; } = string.Empty;
}
