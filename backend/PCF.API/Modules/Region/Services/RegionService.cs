using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.Region.Dtos;
using RegionEntity = PCF.API.Models.Region;

namespace PCF.API.Modules.Region.Services;

public class RegionService(PCFDbContext context) : IRegionService
{
    public async Task<List<RegionDto>> GetAllAsync()
    {
        return await context.Regions
            .AsNoTracking()
            .OrderBy(r => r.CreatedAt)
            .Select(r => new RegionDto
            {
                Id = r.Id,
                Name = r.Name
            })
            .ToListAsync();
    }

    public async Task<RegionDto?> GetByIdAsync(string id)
    {
        return await context.Regions
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RegionDto
            {
                Id = r.Id,
                Name = r.Name
            })
            .FirstOrDefaultAsync();
    }

    public async Task<RegionDto> CreateAsync(RegionDto dto)
    {
        var entity = new RegionEntity
        {
            Name = dto.Name
        };

        context.Regions.Add(entity);
        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<RegionDto?> UpdateAsync(string id, RegionDto dto)
    {
        var entity = await context.Regions.FindAsync(id);
        if (entity == null)
        {
            return null;
        }

        entity.Name = dto.Name;
        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var entity = await context.Regions.FindAsync(id);
        if (entity == null)
        {
            return false;
        }

        context.Regions.Remove(entity);
        await context.SaveChangesAsync();
        return true;
    }
}
