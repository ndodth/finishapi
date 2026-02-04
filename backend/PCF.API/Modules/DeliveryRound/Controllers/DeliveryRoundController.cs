using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.DeliveryRound.Dtos;
using PCF.API.Modules.DeliveryRound.Services;

namespace PCF.API.Modules.DeliveryRound.Controllers;

[ApiController]
[Route("api/delivery-rounds")]
public class DeliveryRoundController(IDeliveryRoundService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var rounds = await service.GetAllAsync();
        return Ok(new { success = true, rounds, totalCount = rounds.Count });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var round = await service.GetByIdAsync(id);
        if (round == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, round });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] DeliveryRoundDto dto)
    {
        var created = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, new { success = true, round = created });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] DeliveryRoundDto dto)
    {
        var round = await service.UpdateAsync(id, dto);
        if (round == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, round });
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
