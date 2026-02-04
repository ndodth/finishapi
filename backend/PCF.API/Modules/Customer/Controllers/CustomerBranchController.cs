using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Customer.Dtos;
using PCF.API.Modules.Customer.Services;

namespace PCF.API.Modules.Customer.Controllers;

[ApiController]
[Route("api/customer-branches")]
public class CustomerBranchController : ControllerBase
{
    private readonly ICustomerBranchService _service;

    public CustomerBranchController(ICustomerBranchService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var branches = await _service.GetAllAsync();
        return Ok(new { success = true, branches });
    }

    [HttpGet("customer/{customerId}")]
    public async Task<IActionResult> GetByCustomerId(string customerId)
    {
        var branches = await _service.GetByCustomerIdAsync(customerId);
        return Ok(new { success = true, branches });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var branch = await _service.GetByIdAsync(id);
        if (branch == null) return NotFound(new { success = false, message = "Branch not found" });
        return Ok(new { success = true, branch });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerBranchRequest request)
    {
        var branch = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = branch.Id }, new { success = true, branch });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateCustomerBranchRequest request)
    {
        var branch = await _service.UpdateAsync(id, request);
        if (branch == null) return NotFound(new { success = false, message = "Branch not found" });
        return Ok(new { success = true, branch });
    }

    [HttpPut("{id}/toggle-active")]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var branch = await _service.ToggleActiveAsync(id);
        if (branch == null) return NotFound(new { success = false, message = "Branch not found" });
        return Ok(new { success = true, branch });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var result = await _service.DeleteAsync(id);
        if (!result) return NotFound(new { success = false, message = "Branch not found" });
        return Ok(new { success = true, message = "Branch deleted successfully" });
    }
}
