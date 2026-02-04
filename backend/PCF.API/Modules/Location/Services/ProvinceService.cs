using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Location.Dtos;
using System.Text.Json;

namespace PCF.API.Modules.Location.Services;

public class ProvinceService : IProvinceService
{
    private readonly PCFDbContext _context;

    public ProvinceService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ProvinceDto>> GetAllAsync()
    {
        var provinces = await _context.Provinces
            .OrderBy(p => p.Id)
            .ToListAsync();

        return provinces.Select(p => new ProvinceDto
        {
            Id = p.Id,
            Name = p.Name, // JSONB string from database
            GeographyId = p.GeographyId
        });
    }

    public async Task<ProvinceDto?> GetByIdAsync(int id)
    {
        var province = await _context.Provinces
            .FirstOrDefaultAsync(p => p.Id == id);

        if (province == null)
            return null;

        return new ProvinceDto
        {
            Id = province.Id,
            Name = province.Name,
            GeographyId = province.GeographyId
        };
    }

    public async Task<ProvinceDto> CreateAsync(CreateProvinceDto dto)
    {
        var province = new Province
        {
            Name = dto.Name,
            GeographyId = dto.GeographyId
        };

        _context.Provinces.Add(province);
        await _context.SaveChangesAsync();

        return new ProvinceDto
        {
            Id = province.Id,
            Name = province.Name,
            GeographyId = province.GeographyId
        };
    }

    public async Task<bool> UpdateAsync(int id, UpdateProvinceDto dto)
    {
        var province = await _context.Provinces.FindAsync(id);
        if (province == null)
            return false;

        province.Name = dto.Name;
        province.GeographyId = dto.GeographyId;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var province = await _context.Provinces.FindAsync(id);
        if (province == null)
            return false;

        _context.Provinces.Remove(province);
        await _context.SaveChangesAsync();
        return true;
    }
}
