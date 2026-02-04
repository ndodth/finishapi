using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Location.Dtos;
using PCF.API.Modules.Location.Services;

namespace PCF.API.Modules.Location.Controllers;

[ApiController]
[Route("api/sub-districts")]
public class SubDistrictController : ControllerBase
{
    private readonly ISubDistrictService _subDistrictService;

    public SubDistrictController(ISubDistrictService subDistrictService)
    {
        _subDistrictService = subDistrictService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var subDistricts = await _subDistrictService.GetAllAsync();
        return Ok(new { success = true, data = subDistricts });
    }

    [HttpGet("district/{districtId}")]
    public async Task<IActionResult> GetByDistrictId(int districtId)
    {
        var subDistricts = await _subDistrictService.GetByDistrictIdAsync(districtId);
        return Ok(new { success = true, data = subDistricts });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var subDistrict = await _subDistrictService.GetByIdAsync(id);
        if (subDistrict == null)
            return NotFound(new { success = false, message = "SubDistrict not found" });

        return Ok(new { success = true, data = subDistrict });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubDistrictDto dto)
    {
        var subDistrict = await _subDistrictService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = subDistrict.Id }, new { success = true, data = subDistrict });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSubDistrictDto dto)
    {
        var subDistrict = await _subDistrictService.UpdateAsync(id, dto);
        if (subDistrict == null)
            return NotFound(new { success = false, message = "SubDistrict not found" });

        return Ok(new { success = true, data = subDistrict });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var success = await _subDistrictService.DeleteAsync(id);
        if (!success)
            return NotFound(new { success = false, message = "SubDistrict not found" });

        return Ok(new { success = true, message = "SubDistrict deleted successfully" });
    }
}
