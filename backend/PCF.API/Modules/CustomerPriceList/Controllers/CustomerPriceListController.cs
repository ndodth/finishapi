using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.CustomerPriceList.Dtos;
using PCF.API.Modules.CustomerPriceList.Services;

namespace PCF.API.Modules.CustomerPriceList.Controllers;

[ApiController]
[Route("api/customer-price-lists")]
public class CustomerPriceListController(ICustomerPriceListService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await service.GetAllAsync();
        return Ok(new { success = true, items, totalCount = items.Count });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var item = await service.GetByIdAsync(id);
        if (item == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, item });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CustomerPriceListDto dto)
    {
        var created = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, new { success = true, item = created });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] CustomerPriceListDto dto)
    {
        var updated = await service.UpdateAsync(id, dto);
        if (updated == null)
        {
            return NotFound();
        }

        return Ok(new { success = true, item = updated });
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
