using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Location.Dtos;
using System.Text.Json;

namespace PCF.API.Modules.Location.Services;

public class DistrictService : IDistrictService
{
    private readonly PCFDbContext _context;

    public DistrictService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<DistrictDto>> GetAllAsync()
    {
        var districts = await _context.Districts
            .OrderBy(d => d.Id)
            .ToListAsync();

        return districts.Select(d => new DistrictDto
        {
            Id = d.Id,
            ProvinceId = d.ProvinceId,
            Name = d.Name
        });
    }

    public async Task<IEnumerable<DistrictDto>> GetByProvinceIdAsync(int provinceId)
    {
        var districts = await _context.Districts
            .Where(d => d.ProvinceId == provinceId)
            .OrderBy(d => d.Id)
            .ToListAsync();

        return districts.Select(d => new DistrictDto
        {
            Id = d.Id,
            ProvinceId = d.ProvinceId,
            Name = d.Name
        });
    }

    public async Task<DistrictDto?> GetByIdAsync(int id)
    {
        var district = await _context.Districts.FindAsync(id);
        if (district == null) return null;

        return new DistrictDto
        {
            Id = district.Id,
            ProvinceId = district.ProvinceId,
            Name = district.Name
        };
    }

    public async Task<DistrictDto> CreateAsync(CreateDistrictDto dto)
    {
        var district = new District
        {
            ProvinceId = dto.ProvinceId,
            Name = dto.Name
        };

        _context.Districts.Add(district);
        await _context.SaveChangesAsync();

        return new DistrictDto
        {
            Id = district.Id,
            ProvinceId = district.ProvinceId,
            Name = district.Name
        };
    }

    public async Task<DistrictDto?> UpdateAsync(int id, UpdateDistrictDto dto)
    {
        var district = await _context.Districts.FindAsync(id);
        if (district == null) return null;

        district.ProvinceId = dto.ProvinceId;
        district.Name = dto.Name;

        await _context.SaveChangesAsync();

        return new DistrictDto
        {
            Id = district.Id,
            ProvinceId = district.ProvinceId,
            Name = district.Name
        };
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var district = await _context.Districts.FindAsync(id);
        if (district == null) return false;

        _context.Districts.Remove(district);
        await _context.SaveChangesAsync();

        return true;
    }
}
