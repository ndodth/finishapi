using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Exceptions;

namespace PCF.API.Modules.Production.Controllers;

[ApiController]
[Route("api/production-lines")]
public class ProductionLineController : ControllerBase
{
    private readonly PCFDbContext _context;

    public ProductionLineController(PCFDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var lines = await _context.ProductionLines
            .Where(l => l.Active)
            .OrderBy(l => l.Seq)
            .Select(l => new
            {
                l.Id,
                l.Seq,
                l.Code,
                Name = l.Name,
                l.Description,
                l.Active,
                l.CreatedAt,
                l.UpdatedAt
            })
            .ToListAsync();

        return Ok(new { success = true, productionLines = lines });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var line = await _context.ProductionLines
            .Where(l => l.Id == id)
            .Select(l => new
            {
                l.Id,
                l.Seq,
                l.Code,
                Name = l.Name,
                l.Description,
                l.Active,
                l.CreatedAt,
                l.UpdatedAt
            })
            .FirstOrDefaultAsync();

        if (line == null)
            return NotFound(new { success = false, message = "Production line not found" });

        return Ok(new { success = true, data = line });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductionLineDto dto)
    {
        // Check if code already exists
        if (await _context.ProductionLines.AnyAsync(l => l.Code == dto.Code))
        {
            throw new AppException("Production line code already exists");
        }
        
        var duplicateName = await _context.ProductionLines.AnyAsync(v => v.Active && 
            ((!string.IsNullOrEmpty(dto.Name) && v.Name.Th == dto.Name) || 
             (!string.IsNullOrEmpty(dto.Name) && v.Name.En == dto.Name)));
             
        if (duplicateName)
        {
            throw new AppException($"Production Line Name Already Used");
        }

        // Get next sequence number
        var maxSeq = await _context.ProductionLines.MaxAsync(l => (int?)l.Seq) ?? 0;

        var line = new ProductionLine
        {
            Id = null!, // Let database trigger generate the ID
            Seq = maxSeq + 1,
            Code = dto.Code,
            Name = new MultiLangString { Th = dto.Name, En = dto.Name },
            Description = dto.Description,
            Active = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.ProductionLines.Add(line);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = line.Id }, new
        {
            success = true,
            data = new
            {
                line.Id,
                line.Seq,
                line.Code,
                Name = line.Name,
                line.Description,
                line.Active
            }
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateProductionLineDto dto)
    {
        var line = await _context.ProductionLines.FindAsync(id);
        if (line == null)
            throw new AppException("Production line not found", StatusCodes.Status404NotFound);

        // Check if code already exists (excluding current line)
        if (await _context.ProductionLines.AnyAsync(l => l.Code == dto.Code && l.Id != id))
        {
            throw new AppException("Production line code already exists");
        }
        
        var duplicateName = await _context.ProductionLines.AnyAsync(v => v.Active && v.Id != id &&
            ((!string.IsNullOrEmpty(dto.Name) && v.Name.Th == dto.Name) || 
             (!string.IsNullOrEmpty(dto.Name) && v.Name.En == dto.Name)));
             
        if (duplicateName)
        {
            throw new AppException($"Production Line Name Already Used");
        }

        line.Code = dto.Code;
        line.Name = new MultiLangString { Th = dto.Name, En = dto.Name };
        line.Description = dto.Description;
        line.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            data = new
            {
                line.Id,
                line.Seq,
                line.Code,
                Name = line.Name,
                line.Description,
                line.Active
            }
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var line = await _context.ProductionLines.FindAsync(id);
        if (line == null)
            return NotFound(new { success = false, message = "Production line not found" });

        // Soft delete - set active to false
        line.Active = false;
        line.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Production line deleted successfully" });
    }
}

public class CreateProductionLineDto
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}

public class UpdateProductionLineDto
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
