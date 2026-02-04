using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Customer.Dtos;
using PCF.API.Modules.Customer.Services;

namespace PCF.API.Modules.Customer.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomerController(ICustomerService CustomerService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var customers = await CustomerService.GetAllAsync();
        return Ok(new { success = true, customers, totalCount = customers.Count });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var customer = await CustomerService.GetByIdAsync(id);
        if (customer == null) return NotFound();
        return Ok(new { success = true, customer });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CustomerDto dto)
    {
        var created = await CustomerService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, new { success = true, customer = created });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateCustomerDto dto)
    {
        var updated = await CustomerService.UpdateAsync(id, dto,null);
        if (updated == null) return NotFound();
        return Ok(new { success = true, customer = updated });
    }

    [HttpPut("{id}/toggle-active")]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var updated = await CustomerService.ToggleActiveAsync(id);
        if (updated == null) return NotFound();
        return Ok(new { success = true, customer = updated });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var deleted = await CustomerService.DeleteAsync(id);
        if (!deleted) return NotFound();
        return Ok(new { success = true });
    }
}
