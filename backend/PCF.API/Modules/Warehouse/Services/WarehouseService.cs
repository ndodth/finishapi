using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.Warehouse.Dtos;

namespace PCF.API.Modules.Warehouse.Services;

public class WarehouseService : IWarehouseService
{
    private readonly PCFDbContext _context;

    public WarehouseService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<GetAllWarehousesResponse> GetAllAsync()
    {
        var warehouses = await _context.Warehouses
            .AsNoTracking()
            .Where(w => w.Active && w.DeletedAt == null)
            .OrderBy(w => w.Name.Th)
            .Select(w => new WarehouseDto
            {
                Id = w.Id,
                Code = w.Code,
                Name = w.Name,
                WarehouseType = w.WarehouseType,
                Active = w.Active,
                CreatedAt = w.CreatedAt,
                UpdatedAt = w.UpdatedAt
            })
            .ToListAsync();

        return new GetAllWarehousesResponse
        {
            Warehouses = warehouses
        };
    }

    public async Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request)
    {
        var warehouse = new Models.Warehouse
        {
            Id = Guid.NewGuid().ToString(),
            Code = request.Code,
            Name = request.Name,
            Active = request.Active ?? true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = request.CreatedBy
        };

        _context.Warehouses.Add(warehouse);
        await _context.SaveChangesAsync();

        return new WarehouseDto
        {
            Id = warehouse.Id,
            Code = warehouse.Code,
            Name = warehouse.Name,
            Active = warehouse.Active,
            CreatedAt = warehouse.CreatedAt,
            UpdatedAt = warehouse.UpdatedAt
        };
    }

    public async Task<WarehouseDto> UpdateAsync(string id, UpdateWarehouseRequest request)
    {
        var warehouse = await _context.Warehouses
            .FirstOrDefaultAsync(w => w.Id == id);

        if (warehouse == null)
        {
            throw new Exception($"Warehouse with ID {id} not found");
        }

        // Update only provided fields
        if (!string.IsNullOrEmpty(request.Code))
            warehouse.Code = request.Code;

        if (request.Name != null)
            warehouse.Name = request.Name;

        if (request.Active.HasValue)
            warehouse.Active = request.Active.Value;

        warehouse.UpdatedAt = DateTime.UtcNow;
        warehouse.UpdatedBy = request.UpdatedBy;

        await _context.SaveChangesAsync();

        return new WarehouseDto
        {
            Id = warehouse.Id,
            Code = warehouse.Code,
            Name = warehouse.Name,
            Active = warehouse.Active,
            CreatedAt = warehouse.CreatedAt,
            UpdatedAt = warehouse.UpdatedAt
        };
    }

    public async Task DeleteAsync(string id)
    {
        var warehouse = await _context.Warehouses
            .FirstOrDefaultAsync(w => w.Id == id);

        if (warehouse == null)
        {
            throw new Exception($"Warehouse with ID {id} not found");
        }

        // Soft delete
        warehouse.Active = false;
        warehouse.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }
}
