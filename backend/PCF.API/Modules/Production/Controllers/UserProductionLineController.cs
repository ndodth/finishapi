using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using System.Security.Claims;

namespace PCF.API.Modules.Production.Controllers;

[ApiController]
[Route("api/user-production-lines")]
public class UserProductionLineController : ControllerBase
{
    private readonly PCFDbContext _context;

    public UserProductionLineController(PCFDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get current user's production lines
    /// Returns empty list if user is not authenticated (no filtering applied)
    /// </summary>
    [HttpGet("my-lines")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMyProductionLines()
    {
        // Get user ID from claims or header
        var userId = GetCurrentUserId();
        
        // If user is not authenticated, return empty list (no filter will be applied)
        if (string.IsNullOrEmpty(userId))
        {
            return Ok(new { success = true, userProductionLines = new List<object>() });
        }

        var lines = await _context.UserProductionLines
            .Where(upl => upl.UserId == userId && upl.Active)
            .Include(upl => upl.ProductionLine)
            .Where(upl => upl.ProductionLine.Active)
            .OrderBy(upl => upl.ProductionLine.Seq)
            .Select(upl => new
            {
                upl.Id,
                upl.UserId,
                upl.ProductionLineId,
                ProductionLine = new
                {
                    upl.ProductionLine.Id,
                    upl.ProductionLine.Seq,
                    upl.ProductionLine.Code,
                    Name = upl.ProductionLine.Name,
                    upl.ProductionLine.Description,
                    upl.ProductionLine.Active
                },
                upl.Active,
                upl.CreatedAt
            })
            .ToListAsync();

        return Ok(new { success = true, userProductionLines = lines });
    }

    /// <summary>
    /// Get production lines for a specific user (admin)
    /// </summary>
    [HttpGet("by-user/{userId}")]
    public async Task<IActionResult> GetByUserId(string userId)
    {
        var lines = await _context.UserProductionLines
            .Where(upl => upl.UserId == userId && upl.Active)
            .Include(upl => upl.ProductionLine)
            .Where(upl => upl.ProductionLine.Active)
            .OrderBy(upl => upl.ProductionLine.Seq)
            .Select(upl => new
            {
                upl.Id,
                upl.UserId,
                upl.ProductionLineId,
                ProductionLine = new
                {
                    upl.ProductionLine.Id,
                    upl.ProductionLine.Seq,
                    upl.ProductionLine.Code,
                    Name = upl.ProductionLine.Name,
                    upl.ProductionLine.Description,
                    upl.ProductionLine.Active
                },
                upl.Active,
                upl.CreatedAt
            })
            .ToListAsync();

        return Ok(new { success = true, userProductionLines = lines });
    }

    /// <summary>
    /// Get all user production line assignments
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var lines = await _context.UserProductionLines
            .Where(upl => upl.Active)
            .Include(upl => upl.ProductionLine)
            .Include(upl => upl.User)
            .OrderBy(upl => upl.User.Username)
            .ThenBy(upl => upl.ProductionLine.Seq)
            .Select(upl => new
            {
                upl.Id,
                upl.UserId,
                UserName = upl.User.Username,
                upl.ProductionLineId,
                ProductionLine = new
                {
                    upl.ProductionLine.Id,
                    upl.ProductionLine.Seq,
                    upl.ProductionLine.Code,
                    Name = upl.ProductionLine.Name
                },
                upl.Active,
                upl.CreatedAt
            })
            .ToListAsync();

        return Ok(new { success = true, userProductionLines = lines });
    }

    /// <summary>
    /// Assign production line to user
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserProductionLineDto dto)
    {
        // Check if assignment already exists
        var existing = await _context.UserProductionLines
            .FirstOrDefaultAsync(upl => upl.UserId == dto.UserId && upl.ProductionLineId == dto.ProductionLineId);

        if (existing != null)
        {
            if (existing.Active)
            {
                return BadRequest(new { success = false, message = "User already assigned to this production line" });
            }
            
            // Reactivate existing assignment
            existing.Active = true;
            existing.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            
            return Ok(new { success = true, data = existing });
        }

        var userProductionLine = new UserProductionLine
        {
            UserId = dto.UserId,
            ProductionLineId = dto.ProductionLineId,
            Active = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedBy = GetCurrentUserId()
        };

        _context.UserProductionLines.Add(userProductionLine);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetByUserId), new { userId = dto.UserId }, new
        {
            success = true,
            data = new
            {
                userProductionLine.Id,
                userProductionLine.UserId,
                userProductionLine.ProductionLineId,
                userProductionLine.Active,
                userProductionLine.CreatedAt
            }
        });
    }

    /// <summary>
    /// Remove production line assignment from user
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var assignment = await _context.UserProductionLines.FindAsync(id);
        if (assignment == null)
        {
            return NotFound(new { success = false, message = "Assignment not found" });
        }

        // Soft delete
        assignment.Active = false;
        assignment.UpdatedAt = DateTime.UtcNow;
        assignment.UpdatedBy = GetCurrentUserId();

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Assignment removed successfully" });
    }

    private string? GetCurrentUserId()
    {
        // Try to get from claims first
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userIdClaim))
        {
            return userIdClaim;
        }

        // Fallback to header (for development/testing)
        if (Request.Headers.TryGetValue("X-User-Id", out var headerUserId))
        {
            return headerUserId.ToString();
        }

        return null;
    }
}

public class CreateUserProductionLineDto
{
    public string UserId { get; set; } = null!;
    public string ProductionLineId { get; set; } = null!;
}
