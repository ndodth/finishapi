using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Location.Dtos;
using PCF.API.Modules.Location.Services;

namespace PCF.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProvinceController : ControllerBase
{
    private readonly IProvinceService _provinceService;

    public ProvinceController(IProvinceService provinceService)
    {
        _provinceService = provinceService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProvinceDto>>> GetAll()
    {
        var provinces = await _provinceService.GetAllAsync();
        return Ok(provinces);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProvinceDto>> GetById(int id)
    {
        var province = await _provinceService.GetByIdAsync(id);
        if (province == null)
            return NotFound();

        return Ok(province);
    }

    [HttpPost]
    public async Task<ActionResult<ProvinceDto>> Create(CreateProvinceDto dto)
    {
        var province = await _provinceService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = province.Id }, province);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateProvinceDto dto)
    {
        var result = await _provinceService.UpdateAsync(id, dto);
        if (!result)
            return NotFound();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _provinceService.DeleteAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }
}
