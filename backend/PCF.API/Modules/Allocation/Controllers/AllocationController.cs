using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Allocation.Dtos;
using PCF.API.Modules.Allocation.Services;

namespace PCF.API.Modules.Allocation.Controllers;

[ApiController]
[Route("api/allocations")]
public class AllocationController(IAllocationService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? roundId)
    {
        var allocations = string.IsNullOrWhiteSpace(roundId)
            ? await service.GetAllAsync()
            : await service.GetByRoundAsync(roundId);

        return Ok(new { success = true, allocations, totalCount = allocations.Count });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var allocation = await service.GetByIdAsync(id);
        if (allocation == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, allocation });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AllocationDto dto)
    {
        var created = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, new { success = true, allocation = created });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] AllocationDto dto)
    {
        var allocation = await service.UpdateAsync(id, dto);
        if (allocation == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, allocation });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var deleted = await service.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return Ok(new { success = true });
    }
}
