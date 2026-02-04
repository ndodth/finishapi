using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.UOM.Dtos;
using PCF.API.Modules.UOM.Services;

namespace PCF.API.Modules.UOM.Controllers;

[ApiController]
[Route("api/uoms")]
public class UomController(IUomService uomService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAllUoms()
    {
        try
        {
            var uoms = await uomService.GetAllUomsAsync();
            return Ok(new { Success = true, Uoms = uoms, TotalCount = uoms.Count });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving UOMs");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUomById(string id)
    {
        try
        {
            var uom = await uomService.GetUomByIdAsync(id);
            if (uom == null)
            {
                return NotFound(new { Success = false, Message = $"UOM with ID '{id}' not found" });
            }
            return Ok(new { Success = true, Uom = uom });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving UOM");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateUom([FromBody] CreateUomDto dto)
    {
        try
        {
            var uom = await uomService.CreateUomAsync(dto);
            return CreatedAtAction(nameof(GetUomById), new { id = uom.Id }, new { Success = true, Message = "UOM created successfully", Uom = uom });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error creating UOM");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUom(string id, [FromBody] UpdateUomDto dto)
    {
        try
        {
            var uom = await uomService.UpdateUomAsync(id, dto);
            return Ok(new { Success = true, Message = "UOM updated successfully", Uom = uom });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error updating UOM");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUom(string id)
    {
        try
        {
            await uomService.DeleteUomAsync(id);
            return Ok(new { Success = true, Message = "UOM deleted successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error deleting UOM");
        }
    }
}