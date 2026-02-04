using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Location.Dtos;
using System.Text.Json;

namespace PCF.API.Modules.Location.Services;

public class SubDistrictService : ISubDistrictService
{
    private readonly PCFDbContext _context;

    public SubDistrictService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<SubDistrictDto>> GetAllAsync()
    {
        var subDistricts = await _context.SubDistricts
            .OrderBy(s => s.Id)
            .ToListAsync();

        return subDistricts.Select(s => new SubDistrictDto
        {
            Id = s.Id,
            DistrictId = s.DistrictId,
            Name = s.Name,
            Postcode = s.Postcode
        });
    }

    public async Task<IEnumerable<SubDistrictDto>> GetByDistrictIdAsync(int districtId)
    {
        var subDistricts = await _context.SubDistricts
            .Where(s => s.DistrictId == districtId)
            .OrderBy(s => s.Id)
            .ToListAsync();

        return subDistricts.Select(s => new SubDistrictDto
        {
            Id = s.Id,
            DistrictId = s.DistrictId,
            Name = s.Name,
            Postcode = s.Postcode
        });
    }

    public async Task<SubDistrictDto?> GetByIdAsync(int id)
    {
        var subDistrict = await _context.SubDistricts.FindAsync(id);
        if (subDistrict == null) return null;

        return new SubDistrictDto
        {
            Id = subDistrict.Id,
            DistrictId = subDistrict.DistrictId,
            Name = subDistrict.Name,
            Postcode = subDistrict.Postcode
        };
    }

    public async Task<SubDistrictDto> CreateAsync(CreateSubDistrictDto dto)
    {
        var subDistrict = new SubDistrict
        {
            DistrictId = dto.DistrictId,
            Name = dto.Name,
            Postcode = dto.Postcode
        };

        _context.SubDistricts.Add(subDistrict);
        await _context.SaveChangesAsync();

        return new SubDistrictDto
        {
            Id = subDistrict.Id,
            DistrictId = subDistrict.DistrictId,
            Name = subDistrict.Name,
            Postcode = subDistrict.Postcode
        };
    }

    public async Task<SubDistrictDto?> UpdateAsync(int id, UpdateSubDistrictDto dto)
    {
        var subDistrict = await _context.SubDistricts.FindAsync(id);
        if (subDistrict == null) return null;

        subDistrict.DistrictId = dto.DistrictId;
        subDistrict.Name = dto.Name;
        subDistrict.Postcode = dto.Postcode;

        await _context.SaveChangesAsync();

        return new SubDistrictDto
        {
            Id = subDistrict.Id,
            DistrictId = subDistrict.DistrictId,
            Name = subDistrict.Name,
            Postcode = subDistrict.Postcode
        };
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var subDistrict = await _context.SubDistricts.FindAsync(id);
        if (subDistrict == null) return false;

        _context.SubDistricts.Remove(subDistrict);
        await _context.SaveChangesAsync();

        return true;
    }
}
