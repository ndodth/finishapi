using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.UOM.Dtos;
using PCF.API.Exceptions;

namespace PCF.API.Modules.UOM.Services;

public class UomService(PCFDbContext context) : IUomService
{
    public async Task<List<UomDto>> GetAllUomsAsync()
    {
        var uoms = await context.UOMs.ToListAsync();
        return uoms.Select(MapToUomDto).ToList();
    }

    public async Task<UomDto?> GetUomByIdAsync(string id)
    {
        var uom = await context.UOMs.FindAsync(id);
        return uom == null ? null : MapToUomDto(uom);
    }

    public async Task<UomDto> CreateUomAsync(CreateUomDto dto)
    {
        if (await context.UOMs.AnyAsync(u => u.Code == dto.Code))
        {
            throw new AppException($"UOM code '{dto.Code}' already exists");
        }
        
        var duplicateName = await context.UOMs.AnyAsync(v => 
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"UOM Name Already Used");
        }

        var uom = new Models.UOM
        {
            Code = dto.Code,
            Name = dto.Name
        };

        context.UOMs.Add(uom);
        await context.SaveChangesAsync();

        return MapToUomDto(uom);
    }

    public async Task<UomDto> UpdateUomAsync(string id, UpdateUomDto dto)
    {
        var uom = await context.UOMs.FindAsync(id);
        if (uom == null)
        {
            throw new AppException($"UOM with ID '{id}' not found", StatusCodes.Status404NotFound);
        }

        if (uom.Code != dto.Code && await context.UOMs.AnyAsync(u => u.Code == dto.Code && u.Id != id))
        {
            throw new AppException($"UOM code '{dto.Code}' already exists");
        }
        
        var duplicateName = await context.UOMs.AnyAsync(v => v.Id != id &&
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"UOM Name Already Used");
        }

        uom.Code = dto.Code;
        uom.Name = dto.Name;
        uom.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        return MapToUomDto(uom);
    }

    public async Task DeleteUomAsync(string id)
    {
        var uom = await context.UOMs.FindAsync(id);
        if (uom == null)
        {
            throw new InvalidOperationException($"UOM with ID '{id}' not found");
        }

        context.UOMs.Remove(uom);
        await context.SaveChangesAsync();
    }

    private UomDto MapToUomDto(Models.UOM uom)
    {
        return new UomDto
        {
            Id = uom.Id,
            Code = uom.Code,
            Name = uom.Name,
            CreatedAt = uom.CreatedAt,
            UpdatedAt = uom.UpdatedAt
        };
    }
}
