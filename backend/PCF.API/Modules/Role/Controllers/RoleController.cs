using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Role.Dtos;
using PCF.API.Modules.Role.Services;

namespace PCF.API.Modules.Role.Controllers;

[ApiController]
[Route("api/roles")]
public class RoleController(IRoleService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1, 
        [FromQuery] int limit = 10, 
        [FromQuery] string? keyword = null,
        [FromQuery] string locale = "th"
        )
    {
        var result = await service.GetAllRolesAsync(page, limit, keyword,locale);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var item = await service.GetRoleByIdAsync(id);
        if (item == null)
        {
            return NotFound();
        }
        return Ok(new {data = item , success = true});
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateRoleDto itemDto)
    {
        var item = await service.CreateRoleAsync(itemDto);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, UpdateRoleDto itemDto)
    {
        var item = await service.UpdateRoleAsync(id, itemDto);
        if (item == null)
        {
            return NotFound();
        }
        return Ok(new {data = item});
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var success = await service.DeleteRoleAsync(id);
        if (!success)
        {
            return NotFound();
        }
        return NoContent();
    }
}