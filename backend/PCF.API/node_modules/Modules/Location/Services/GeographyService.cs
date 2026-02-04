using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Location.Dtos;

namespace PCF.API.Modules.Location.Services;

public class GeographyService : IGeographyService
{
    private readonly PCFDbContext _context;

    public GeographyService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GeographyDto>> GetAllAsync()
    {
        var geographies = await _context.Geographies
            .OrderBy(g => g.Id)
            .ToListAsync();

        return geographies.Select(g => new GeographyDto
        {
            Id = g.Id,
            Name = g.Name // JSONB string from database
        });
    }

    public async Task<GeographyDto?> GetByIdAsync(int id)
    {
        var geography = await _context.Geographies
            .FirstOrDefaultAsync(g => g.Id == id);

        if (geography == null)
            return null;

        return new GeographyDto
        {
            Id = geography.Id,
            Name = geography.Name
        };
    }

    public async Task<GeographyDto> CreateAsync(CreateGeographyDto dto)
    {
        var geography = new Geography
        {
            Name = dto.Name
        };

        _context.Geographies.Add(geography);
        await _context.SaveChangesAsync();

        return new GeographyDto
        {
            Id = geography.Id,
            Name = geography.Name
        };
    }

    public async Task<bool> UpdateAsync(int id, UpdateGeographyDto dto)
    {
        var geography = await _context.Geographies.FindAsync(id);
        if (geography == null)
            return false;

        geography.Name = dto.Name;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var geography = await _context.Geographies.FindAsync(id);
        if (geography == null)
            return false;

        _context.Geographies.Remove(geography);
        await _context.SaveChangesAsync();
        return true;
    }
}
