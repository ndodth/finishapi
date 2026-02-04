using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Location.Dtos;
using PCF.API.Modules.Location.Services;

namespace PCF.API.Modules.Location.Controllers;

[ApiController]
[Route("api/districts")]
public class DistrictController : ControllerBase
{
    private readonly IDistrictService _districtService;

    public DistrictController(IDistrictService districtService)
    {
        _districtService = districtService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var districts = await _districtService.GetAllAsync();
        return Ok(new { success = true, data = districts });
    }

    [HttpGet("province/{provinceId}")]
    public async Task<IActionResult> GetByProvinceId(int provinceId)
    {
        var districts = await _districtService.GetByProvinceIdAsync(provinceId);
        return Ok(new { success = true, data = districts });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var district = await _districtService.GetByIdAsync(id);
        if (district == null)
            return NotFound(new { success = false, message = "District not found" });

        return Ok(new { success = true, data = district });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDistrictDto dto)
    {
        var district = await _districtService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = district.Id }, new { success = true, data = district });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateDistrictDto dto)
    {
        var district = await _districtService.UpdateAsync(id, dto);
        if (district == null)
            return NotFound(new { success = false, message = "District not found" });

        return Ok(new { success = true, data = district });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var success = await _districtService.DeleteAsync(id);
        if (!success)
            return NotFound(new { success = false, message = "District not found" });

        return Ok(new { success = true, message = "District deleted successfully" });
    }
}
