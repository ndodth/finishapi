using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Purchase.Dtos;
using PCF.API.Modules.Purchase.Services;

namespace PCF.API.Modules.Purchase.Controllers;

[ApiController]
[Route("api/purchase")]
public class PurchaseController : ControllerBase
{
    private readonly IPurchaseService _service;
    private readonly IPurchaseService _purchaseService;

    public PurchaseController(IPurchaseService service)
    {
        _service = service;
        _purchaseService = service;
    }
    
    /* [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int limit = 10)
    {
        var result = await _service.GetAllPurchasesAsync(page, limit);
        return Ok(result);
    } */

    /* [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var item = await _service.GetPurchaseByIdAsync(id);
        if (item == null)
        {
            return NotFound();
        }
        return Ok(new {data = item});
    } */

    /* [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreatePurchaseDto dto)
    {
        try
        {
            var purchase = await _service.CreatePurchaseAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = purchase.Id }, new { Success = true, Message = "Purchase created successfully", Purchase = purchase });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error creating purchase");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdatePurchase(string id, [FromBody] UpdatePurchaseDto dto)
    {
        try
        {
            var purchase = await _service.UpdatePurchaseAsync(id, dto);
            return Ok(new { Success = true, Message = "Purchase updated successfully", Purchase = purchase });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error updating purchase");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(string id)
    {
        try
        {
            await _service.DeletePurchaseAsync(id);
            return Ok(new { Success = true, Message = "Purchase deleted successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error deleting purchase");
        }
    } */

    // GET api/purchase
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PurchaseDto>>> GetAll()
    {
        var result = await _purchaseService.GetAllAsync();
        return Ok(result);
    }

    // GET api/purchase/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<PurchaseDto>> GetById(string id)
    {
        var result = await _purchaseService.GetByIdAsync(id);
        if (result == null) return NotFound();
        return Ok(result);
    }

    // POST api/purchase
    [HttpPost]
    public async Task<ActionResult<PurchaseDto>> Create([FromBody] PurchaseCreateDto dto)
    {
        var created = await _purchaseService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // PUT api/purchase/{id}
    [HttpPut("{id}")]
    public async Task<ActionResult<PurchaseDto>> Update(string id, [FromBody] PurchaseUpdateDto dto)
    {
        var result = await _purchaseService.UpdateAsync(id, dto);
        if (result == null) return NotFound();
        return Ok(result);
    }

    // DELETE api/purchase/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var ok = await _purchaseService.DeleteAsync(id);
        if (!ok) return NotFound();
        return NoContent();
    }
}
