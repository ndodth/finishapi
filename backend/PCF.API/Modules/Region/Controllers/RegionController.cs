using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Region.Dtos;
using PCF.API.Modules.Region.Services;

namespace PCF.API.Modules.Region.Controllers;

[ApiController]
[Route("api/regions")]
public class RegionController(IRegionService regionService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var regions = await regionService.GetAllAsync();
        return Ok(new { success = true, regions, totalCount = regions.Count });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var region = await regionService.GetByIdAsync(id);
        if (region == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, region });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RegionDto dto)
    {
        var result = await regionService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, new { success = true, region = result });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] RegionDto dto)
    {
        var region = await regionService.UpdateAsync(id, dto);
        if (region == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, region });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var deleted = await regionService.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return Ok(new { success = true });
    }
}
