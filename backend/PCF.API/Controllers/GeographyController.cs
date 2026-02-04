using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Location.Dtos;
using PCF.API.Modules.Location.Services;

namespace PCF.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GeographyController : ControllerBase
{
    private readonly IGeographyService _geographyService;

    public GeographyController(IGeographyService geographyService)
    {
        _geographyService = geographyService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GeographyDto>>> GetAll()
    {
        var geographies = await _geographyService.GetAllAsync();
        return Ok(geographies);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<GeographyDto>> GetById(int id)
    {
        var geography = await _geographyService.GetByIdAsync(id);
        if (geography == null)
            return NotFound();

        return Ok(geography);
    }

    [HttpPost]
    public async Task<ActionResult<GeographyDto>> Create(CreateGeographyDto dto)
    {
        var geography = await _geographyService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = geography.Id }, geography);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateGeographyDto dto)
    {
        var result = await _geographyService.UpdateAsync(id, dto);
        if (!result)
            return NotFound();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _geographyService.DeleteAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }
}
