using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Purchase.Dtos;

namespace PCF.API.Modules.Purchase.Services;

public class PurchaseService : IPurchaseService
{
    private readonly PCFDbContext _context;

    public PurchaseService(PCFDbContext context)
    {
        _context = context;
    }

    /* public async Task<PaginatedPurchaseResponseDto> GetAllPurchasesAsync(int page, int limit)
    {
        if (limit <= 0) limit = 10;
        if (page <= 0) page = 1;

        var total = await _context.PurchaseOrderLines.CountAsync();
        var items = await _context.PurchaseOrderLines
            .Select(u => new PurchaseDto
            {
                Id = u.Id,
                PoId = u.PoId,
                ProductName = u.ProductId,
                Qty = u.Qty,
                UomctName = u.UomId,
                UnitCost = u.UnitCost,
                Active = true,
                //CreatedAt = u.CreatedAt,
                //UpdatedAt = u.UpdatedAt ?? u.CreatedAt
            })
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync();
        
        var pagination = PaginationHelper.Paginate(total, page, limit);
        pagination.PageTotalItems = items.Count;

        return new PaginatedPurchaseResponseDto
        {
            Data = items,
            Pagination = pagination
        };
    } */

    /* public async Task<PurchaseDto?> GetPurchaseByIdAsync(string id)
    {
        var purchase = await _context.PurchaseOrderLines
            .Where(u => u.Id == id)
            .Select(u => new PurchaseDto
            {
                Id = u.Id,
                PoId = u.PoId,
                ProductName = u.ProductId,
                Qty = u.Qty,
                UomctName = u.UomId,
                UnitCost = u.UnitCost,
                Active = true,
                //CreatedAt = u.CreatedAt,
                //UpdatedAt = u.UpdatedAt ?? u.CreatedAt
            })
            .FirstOrDefaultAsync();

        return purchase;
    } */

    /* public async Task<PurchaseDto> CreatePurchaseAsync(CreatePurchaseDto purchaseDto)
    {
        var purchase = new API.Models.PurchaseOrderLine
        {
            PoId = purchaseDto.PoId,
            ProductId = purchaseDto.PoId,
            Qty = purchaseDto.Qty,
            UomId = purchaseDto.UomId,
            UnitCost = purchaseDto.UnitCost,
            LineCost = purchaseDto.LineCost,
        };

        _context.PurchaseOrderLines.Add(purchase);
        await _context.SaveChangesAsync();

        var createdPurchaseDto = await GetPurchaseByIdAsync(purchase.Id);
        if (createdPurchaseDto == null)
        {
            throw new InvalidOperationException("Could not retrieve Purchase after creation.");
        }
        return createdPurchaseDto;
    } */

    /* public async Task<PurchaseDto?> UpdatePurchaseAsync(string id, UpdatePurchaseDto purchaseDto)
    {
        var purchase = await _context.PurchaseOrderLines
            .FirstOrDefaultAsync(u => u.Id == id);

        if (purchase == null)
        {
            return null;
        }

        if (purchaseDto.PoId != null) purchase.PoId = purchaseDto.PoId;
        if (purchaseDto.ProductId != null) purchase.ProductId = purchaseDto.ProductId;
        if (purchaseDto.Qty > 0) purchase.Qty = purchaseDto.Qty;
        if (purchaseDto.UomId != null) purchase.UomId = purchaseDto.UomId;
        if (purchaseDto.UnitCost >0) purchase.UnitCost = purchaseDto.UnitCost;
        if (purchaseDto.LineCost >0) purchase.LineCost = purchaseDto.LineCost;
        
        purchase.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return await GetPurchaseByIdAsync(id);
    } */

    /* public async Task<bool> DeletePurchaseAsync(string id)
    {
        var purchase = await _context.PurchaseOrderLines.FindAsync(id);
        if (purchase == null)
        {
            return false;
        }

        _context.PurchaseOrderLines.Remove(purchase);
        await _context.SaveChangesAsync();
        return true;
    } */

      // GET api/purchase
    public async Task<List<PurchaseDto>> GetAllAsync()
    {
        var query =
            from line in _context.PurchaseOrderLines
            join po in _context.PurchaseOrders on line.PurchaseOrderId equals po.Id
            join product in _context.Products on line.ProductSkuId equals product.Id
            join uom in _context.UOMs on line.UomId equals uom.Id
            select new PurchaseDto
            {
                Id            = line.Id,
                PoId          = po.Id,
                OrderDate     = po.OrderDate,
                ExpectedDate  = po.ExpectedDeliveryDate,
                // ExpectedRound = po.ExpectedRound,
                Status        = po.Status,
                ProductName   = product.Name,
                Qty           = line.Quantity,
                UomctName     = uom.Name,
                UnitCost      = line.UnitCost ?? 0,
                Active        = product.Active,

                //CreatedAt     = line.CreatedAt,
                //UpdatedAt     = line.UpdatedAt
            };

        return await query.AsNoTracking().ToListAsync();
    }

    // GET api/purchase/{id}
    public async Task<PurchaseDto?> GetByIdAsync(string id)
    {
        var query =
            from line in _context.PurchaseOrderLines
            join po in _context.PurchaseOrders on line.PurchaseOrderId equals po.Id
            join product in _context.Products on line.ProductSkuId equals product.Id
            join uom in _context.UOMs on line.UomId equals uom.Id
            where line.Id == id
            select new PurchaseDto
            {
                Id            = line.Id,
                PoId          = po.Id,
                OrderDate     = po.OrderDate,
                ExpectedDate  = po.ExpectedDeliveryDate,
                // ExpectedRound = po.ExpectedRound,
                Status        = po.Status,

                ProductName   = product.Name,
                Qty           = line.Quantity,
                UomctName     = uom.Name,
                UnitCost      = line.UnitCost ?? 0,
                Active        = product.Active,

                //CreatedAt     = line.CreatedAt,
                //UpdatedAt     = line.UpdatedAt
            };

        return await query.AsNoTracking().FirstOrDefaultAsync();
    }

    // POST api/purchase
    public async Task<PurchaseDto> CreateAsync(PurchaseCreateDto dto)
    {
        // ตรวจสอบ FK ให้ครบ
        var po = await _context.PurchaseOrders.FindAsync(dto.PoId)
                 ?? throw new KeyNotFoundException("Purchase order not found");

        var product = await _context.Products.FindAsync(dto.ProductId)
                      ?? throw new KeyNotFoundException("Product not found");

        var uom = await _context.UOMs.FindAsync(dto.UomId)
                  ?? throw new KeyNotFoundException("UOM not found");

        // อัปเดตสถานะ active ของสินค้า ถ้าต้องการ
        product.Active = dto.Active;

        var line = new PurchaseOrderLine
        {
            Id        = Guid.NewGuid().ToString(),
            PurchaseOrderId      = po.Id,
            ProductSkuId = product.Id,
            UomId     = uom.Id,
            Quantity       = dto.Qty,
            UnitCost  = dto.UnitCost,
            LineCost  = dto.Qty * dto.UnitCost,
            //CreatedAt = now,
            //UpdatedAt = now
        };

        _context.PurchaseOrderLines.Add(line);
        await _context.SaveChangesAsync();

        return new PurchaseDto
        {
            Id            = line.Id,
            PoId          = po.Id,
            OrderDate     = po.OrderDate,
            ExpectedDate  = po.ExpectedDeliveryDate,
            // ExpectedRound = po.ExpectedRound,
            Status        = po.Status,

            ProductName   = product.Name,
            Qty           = line.Quantity,
            UomctName     = uom.Name,
            UnitCost      = line.UnitCost ?? 0,
            Active        = product.Active,

            //CreatedAt     = line.CreatedAt,
            //UpdatedAt     = line.UpdatedAt
        };
    }

    // PUT api/purchase/{id}
    public async Task<PurchaseDto?> UpdateAsync(string id, PurchaseUpdateDto dto)
    {
        var line = await _context.PurchaseOrderLines
            .Include(l => l.PurchaseOrder)
            .Include(l => l.ProductSku)
            .Include(l => l.Uom)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (line == null)
            return null;

        line.Quantity       = dto.Qty;
        line.UnitCost  = dto.UnitCost;
        line.LineCost  = dto.Qty * dto.UnitCost;
        //line.UpdatedAt = DateTime.UtcNow;

        line.ProductSku.Active    = dto.Active;
        line.ProductSku.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var po      = line.PurchaseOrder;
        var product = line.ProductSku;
        var uom     = line.Uom;

        return new PurchaseDto
        {
            Id            = line.Id,
            PoId          = po.Id,
            OrderDate     = po.OrderDate,
            ExpectedDate  = po.ExpectedDeliveryDate,
            // ExpectedRound = po.ExpectedRound,
            Status        = po.Status,

            ProductName   = product.Name,
            Qty           = line.Quantity,
            UomctName     = uom?.Name ?? new(),
            UnitCost      = line.UnitCost ?? 0,
            Active        = product.Active,

            //CreatedAt     = line.CreatedAt,
            //UpdatedAt     = line.UpdatedAt
        };
    }

    // DELETE api/purchase/{id}
    public async Task<bool> DeleteAsync(string id)
    {
        var line = await _context.PurchaseOrderLines.FindAsync(id);
        if (line == null)
            return false;

        _context.PurchaseOrderLines.Remove(line);
        await _context.SaveChangesAsync();
        return true;
    }
}