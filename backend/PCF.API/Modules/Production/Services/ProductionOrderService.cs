using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Production.Dtos;

namespace PCF.API.Modules.Production.Services;

public class ProductionOrderService : IProductionOrderService
{
    private readonly PCFDbContext _context;

    public ProductionOrderService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ProductionOrderDto>> GetAllAsync()
    {
        var orders = await _context.ProductionOrders
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<ProductionOrderDto?> GetByIdAsync(string id)
    {
        var order = await _context.ProductionOrders.FindAsync(id);
        return order == null ? null : MapToDto(order);
    }

    public async Task<IEnumerable<ProductionOrderDto>> GetByOrderIdAsync(string orderId)
    {
        var orders = await _context.ProductionOrders
            .Where(x => x.OrderId == orderId)
            .Include(x => x.SalesOrder) // Include SalesOrder to access date
            .OrderBy(x => x.SalesOrder.CreatedAt) // Sort by Sales Order's creation date (Oldest First)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<IEnumerable<ProductionOrderDto>> GetByStatusAsync(string status)
    {
        var orders = await _context.ProductionOrders
            .Where(x => x.Status == status)
            .Include(x => x.SalesOrder) // ✅ Include SalesOrder
            .Include(x => x.ProductionLine)
            .Where(x => x.Status == status)
            // ✅ Sort by Sales Order's creation date (Oldest First)
            .OrderBy(x => x.SalesOrder.CreatedAt)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<IEnumerable<ProductionOrderDto>> GetByProductionLineIdAsync(string productionLineId)
    {
        var orders = await _context.ProductionOrders
            .Where(x => x.ProductionLineId == productionLineId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<ProductionOrderDto> CreateAsync(CreateProductionOrderDto dto, string? userId = null)
    {
        var now = DateTime.UtcNow;
        var order = new ProductionOrder
        {
            Id = null!, // Let DB auto-generate
            OrderId = dto.OrderId,
            ProductionLineId = dto.ProductionLineId,
            ProductSkuId = dto.ProductSkuId,
            BomId = dto.BomId,
            TargetQuantity = dto.TargetQuantity,
            UomId = dto.UomId,
            ProductionDate = dto.ProductionDate,
            DueDate = dto.DueDate,
            Status = "OPEN",
            Notes = dto.Notes,
            CreatedAt = now,
            CreatedBy = userId,
            UpdatedAt = now,
            UpdatedBy = userId
        };

        _context.ProductionOrders.Add(order);
        await _context.SaveChangesAsync();

        return MapToDto(order);
    }

    public async Task<ProductionOrderDto?> UpdateAsync(string id, UpdateProductionOrderDto dto, string? userId = null)
    {
        var order = await _context.ProductionOrders.FindAsync(id);
        if (order == null) return null;

        if (dto.BomId != null) order.BomId = dto.BomId;
        if (dto.TargetQuantity.HasValue) order.TargetQuantity = dto.TargetQuantity.Value;
        if (dto.UomId != null) order.UomId = dto.UomId;
        if (dto.ProductionDate.HasValue) order.ProductionDate = dto.ProductionDate.Value;
        if (dto.DueDate.HasValue) order.DueDate = dto.DueDate.Value;
        if (dto.Notes != null) order.Notes = dto.Notes;

        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task<ProductionOrderDto?> UpdateStatusAsync(string id, string status, string? userId = null)
    {
        var order = await _context.ProductionOrders.FindAsync(id);
        if (order == null) return null;

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var order = await _context.ProductionOrders.FindAsync(id);
        if (order == null) return false;

        _context.ProductionOrders.Remove(order);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ProductionOrderDto?> GetExistingOrderAsync(string orderId, string productSkuId)
    {
        var order = await _context.ProductionOrders
            .FirstOrDefaultAsync(x => x.OrderId == orderId && x.ProductSkuId == productSkuId);

        return order == null ? null : MapToDto(order);
    }

    private static ProductionOrderDto MapToDto(ProductionOrder order)
    {
        return new ProductionOrderDto
        {
            Id = order.Id,
            OrderId = order.OrderId,
            ProductionLineId = order.ProductionLineId,
            ProductSkuId = order.ProductSkuId,
            BomId = order.BomId,
            TargetQuantity = order.TargetQuantity,
            UomId = order.UomId,
            ProductionDate = order.ProductionDate,
            DueDate = order.DueDate,
            Status = order.Status,
            Notes = order.Notes,
            CreatedAt = order.CreatedAt,
            CreatedBy = order.CreatedBy,
            UpdatedAt = order.UpdatedAt,
            UpdatedBy = order.UpdatedBy
        };
    }
}
