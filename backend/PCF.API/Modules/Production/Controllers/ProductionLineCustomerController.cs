using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;

namespace PCF.API.Modules.Production.Controllers;

[ApiController]
[Route("api/production-line-customers")]
public class ProductionLineCustomerController : ControllerBase
{
    private readonly PCFDbContext _context;

    public ProductionLineCustomerController(PCFDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var plcs = await _context.ProductionLineCustomers
            .Include(plc => plc.ProductionLine)
            .Include(plc => plc.Customer)
            .Where(plc => plc.Active)
            .Select(plc => new
            {
                plc.Id,
                plc.ProductionLineId,
                plc.CustomerId,
                plc.Active,
                ProductionLine = plc.ProductionLine != null ? new
                {
                    plc.ProductionLine.Id,
                    plc.ProductionLine.Seq,
                    plc.ProductionLine.Code,
                    Name = plc.ProductionLine.Name,
                    plc.ProductionLine.Active
                } : null,
                Customer = plc.Customer != null ? new
                {
                    plc.Customer.Id,
                    plc.Customer.Code,
                    Name = plc.Customer.Name
                } : null
            })
            .ToListAsync();

        return Ok(new { success = true, productionLineCustomers = plcs });
    }

    [HttpGet("by-line/{productionLineId}")]
    public async Task<IActionResult> GetByProductionLine(string productionLineId)
    {
        var customers = await _context.ProductionLineCustomers
            .Include(plc => plc.Customer)
            .Where(plc => plc.ProductionLineId == productionLineId && plc.Active)
            .Select(plc => new
            {
                plc.Customer.Id,
                plc.Customer.Code,
                Name = plc.Customer.Name
            })
            .ToListAsync();

        return Ok(new { success = true, customers });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductionLineCustomerDto dto)
    {
        // Check if production line exists
        var productionLine = await _context.ProductionLines.FindAsync(dto.ProductionLineId);
        if (productionLine == null)
            return NotFound(new { success = false, message = "Production line not found" });

        // Check if customer exists
        var customer = await _context.Customers.FindAsync(dto.CustomerId);
        if (customer == null)
            return NotFound(new { success = false, message = "Customer not found" });

        // Check if mapping already exists
        var existing = await _context.ProductionLineCustomers
            .FirstOrDefaultAsync(plc => plc.ProductionLineId == dto.ProductionLineId && plc.CustomerId == dto.CustomerId);

        if (existing != null)
        {
            if (existing.Active)
            {
                return BadRequest(new { success = false, message = "This customer is already assigned to this production line" });
            }
            else
            {
                // Reactivate existing mapping
                existing.Active = true;
                existing.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        existing.Id,
                        existing.ProductionLineId,
                        existing.CustomerId,
                        existing.Active
                    }
                });
            }
        }

        var plc = new ProductionLineCustomer
        {
            Id = null!, // Let database trigger generate the ID
            ProductionLineId = dto.ProductionLineId,
            CustomerId = dto.CustomerId,
            Active = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.ProductionLineCustomers.Add(plc);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = plc.Id }, new
        {
            success = true,
            data = new
            {
                plc.Id,
                plc.ProductionLineId,
                plc.CustomerId,
                plc.Active
            }
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var plc = await _context.ProductionLineCustomers.FindAsync(id);
        if (plc == null)
            return NotFound(new { success = false, message = "Production line customer mapping not found" });

        // Soft delete
        plc.Active = false;
        plc.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Production line customer mapping deleted successfully" });
    }
}

public class CreateProductionLineCustomerDto
{
    public string ProductionLineId { get; set; } = null!;
    public string CustomerId { get; set; } = null!;
}
