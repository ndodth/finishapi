using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.Allocation.Dtos;
using AllocationEntity = PCF.API.Models.Allocation;

namespace PCF.API.Modules.Allocation.Services;

public class AllocationService(PCFDbContext context) : IAllocationService
{
    public async Task<List<AllocationDto>> GetAllAsync()
    {
        return await context.Allocations
            .AsNoTracking()
            .OrderBy(a => a.RoundId)
            .ThenBy(a => a.CustomerId)
            .ThenBy(a => a.ProductId)
            .Select(Project())
            .ToListAsync();
    }

    public async Task<List<AllocationDto>> GetByRoundAsync(string roundId)
    {
        return await context.Allocations
            .AsNoTracking()
            .Where(a => a.RoundId == roundId)
            .OrderBy(a => a.CustomerId)
            .Select(Project())
            .ToListAsync();
    }

    public async Task<AllocationDto?> GetByIdAsync(string id)
    {
        return await context.Allocations
            .Where(a => a.Id == id)
            .Select(Project())
            .FirstOrDefaultAsync();
    }

    public async Task<AllocationDto> CreateAsync(AllocationDto dto)
    {
        var entity = new AllocationEntity
        {
            RoundId = dto.RoundId,
            CustomerId = dto.CustomerId,
            ProductId = dto.ProductId,
            QtyBase = dto.QtyBase
        };

        context.Allocations.Add(entity);
        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<AllocationDto?> UpdateAsync(string id, AllocationDto dto)
    {
        var entity = await context.Allocations.FindAsync(id);
        if (entity == null)
        {
            return null;
        }

        entity.RoundId = dto.RoundId;
        entity.CustomerId = dto.CustomerId;
        entity.ProductId = dto.ProductId;
        entity.QtyBase = dto.QtyBase;

        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var entity = await context.Allocations.FindAsync(id);
        if (entity == null)
        {
            return false;
        }

        context.Allocations.Remove(entity);
        await context.SaveChangesAsync();
        return true;
    }

    private static Expression<Func<AllocationEntity, AllocationDto>> Project()
    {
        return allocation => new AllocationDto
        {
            Id = allocation.Id,
            RoundId = allocation.RoundId,
            CustomerId = allocation.CustomerId,
            ProductId = allocation.ProductId,
            QtyBase = allocation.QtyBase
        };
    }
}
