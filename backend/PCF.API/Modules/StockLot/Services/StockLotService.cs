using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.StockLot.Dtos;
using static PCF.API.Modules.StockLot.Dtos.PoReceivedSummaryRowDto;

namespace PCF.API.Modules.StockLot.Services;

public class StockLotService : IStockLotService
{
    private readonly PCFDbContext _context;

    public StockLotService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<List<StockLotDto>> GetAllAsync()
    {
        var stockLots = await _context.StockLots
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new StockLotDto
            {
                Id = x.Id,
                ProductSkuId = x.ProductSkuId,
                WarehouseId = x.WarehouseId,
                Quantity = x.Quantity,
                UomId = x.UomId,
                ReceivedDate = x.ReceivedDate,
                ManufactureDate = x.ManufactureDate,
                ExpiryDate = x.ExpiryDate,
                UnitCost = x.UnitCost,
                SourceType = x.SourceType,
                ProductionBatchId = x.ProductionBatchId,
                IsReject = x.IsReject,
                RejectStockId = x.RejectStockId,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .ToListAsync();

        return stockLots;
    }

    public async Task<StockLotDto?> GetByIdAsync(string id)
    {
        var stockLot = await _context.StockLots
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new StockLotDto
            {
                Id = x.Id,
                ProductSkuId = x.ProductSkuId,
                WarehouseId = x.WarehouseId,
                Quantity = x.Quantity,
                UomId = x.UomId,
                ReceivedDate = x.ReceivedDate,
                ManufactureDate = x.ManufactureDate,
                ExpiryDate = x.ExpiryDate,
                UnitCost = x.UnitCost,
                SourceType = x.SourceType,
                ProductionBatchId = x.ProductionBatchId,
                IsReject = x.IsReject,
                RejectStockId = x.RejectStockId,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .FirstOrDefaultAsync();

        return stockLot;
    }

    public async Task<List<StockLotDto>> GetByProductSkuAsync(string productSkuId)
    {
        var stockLots = await _context.StockLots
            .AsNoTracking()
            .Where(x => x.ProductSkuId == productSkuId)
            .OrderBy(x => x.ReceivedDate) // FIFO ordering
            .Select(x => new StockLotDto
            {
                Id = x.Id,
                ProductSkuId = x.ProductSkuId,
                WarehouseId = x.WarehouseId,
                Quantity = x.Quantity,
                UomId = x.UomId,
                ReceivedDate = x.ReceivedDate,
                ManufactureDate = x.ManufactureDate,
                ExpiryDate = x.ExpiryDate,
                UnitCost = x.UnitCost,
                SourceType = x.SourceType,
                ProductionBatchId = x.ProductionBatchId,
                IsReject = x.IsReject,
                RejectStockId = x.RejectStockId,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .ToListAsync();

        return stockLots;
    }

    public async Task<List<StockLotDto>> GetByWarehouseAsync(string warehouseId)
    {
        var stockLots = await _context.StockLots
            .AsNoTracking()
            .Where(x => x.WarehouseId == warehouseId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new StockLotDto
            {
                Id = x.Id,
                ProductSkuId = x.ProductSkuId,
                WarehouseId = x.WarehouseId,
                Quantity = x.Quantity,
                UomId = x.UomId,
                ReceivedDate = x.ReceivedDate,
                ManufactureDate = x.ManufactureDate,
                ExpiryDate = x.ExpiryDate,
                UnitCost = x.UnitCost,
                SourceType = x.SourceType,
                ProductionBatchId = x.ProductionBatchId,
                IsReject = x.IsReject,
                RejectStockId = x.RejectStockId,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .ToListAsync();

        return stockLots;
    }

    public async Task<StockLotDto> CreateAsync(CreateStockLotRequest request)
    {
        var stockLot = new Models.StockLot
        {
            Id = GenerateStockLotId(),
            ProductSkuId = request.ProductSkuId,
            WarehouseId = request.WarehouseId,
            Quantity = request.Quantity,
            UomId = request.UomId,
            ReceivedDate = request.ReceivedDate ?? DateTime.UtcNow,
            ManufactureDate = request.ManufactureDate,
            ExpiryDate = request.ExpiryDate,
            UnitCost = request.UnitCost,
            SourceType = request.SourceType,
            ProductionBatchId = request.ProductionBatchId,
            IsReject = request.IsReject,
            RejectStockId = request.RejectStockId,
            Status = request.Status,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = request.CreatedBy,
            UpdatedAt = DateTime.UtcNow,
            UpdatedBy = request.CreatedBy
        };

        _context.StockLots.Add(stockLot);
        await _context.SaveChangesAsync();

        return new StockLotDto
        {
            Id = stockLot.Id,
            ProductSkuId = stockLot.ProductSkuId,
            WarehouseId = stockLot.WarehouseId,
            Quantity = stockLot.Quantity,
            UomId = stockLot.UomId,
            ReceivedDate = stockLot.ReceivedDate,
            ManufactureDate = stockLot.ManufactureDate,
            ExpiryDate = stockLot.ExpiryDate,
            UnitCost = stockLot.UnitCost,
            SourceType = stockLot.SourceType,
            ProductionBatchId = stockLot.ProductionBatchId,
            IsReject = stockLot.IsReject,
            RejectStockId = stockLot.RejectStockId,
            Status = stockLot.Status,
            CreatedAt = stockLot.CreatedAt,
            CreatedBy = stockLot.CreatedBy,
            UpdatedAt = stockLot.UpdatedAt,
            UpdatedBy = stockLot.UpdatedBy
        };
    }

    public async Task<StockLotDto?> UpdateAsync(string id, UpdateStockLotRequest request)
    {
        var stockLot = await _context.StockLots.FindAsync(id);
        if (stockLot == null) return null;

        if (request.Quantity.HasValue) stockLot.Quantity = request.Quantity.Value;
        if (request.ManufactureDate.HasValue) stockLot.ManufactureDate = request.ManufactureDate;
        if (request.ExpiryDate.HasValue) stockLot.ExpiryDate = request.ExpiryDate;
        if (request.UnitCost.HasValue) stockLot.UnitCost = request.UnitCost;
        if (!string.IsNullOrEmpty(request.Status)) stockLot.Status = request.Status;
        if (!string.IsNullOrEmpty(request.UpdatedBy)) stockLot.UpdatedBy = request.UpdatedBy;

        stockLot.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new StockLotDto
        {
            Id = stockLot.Id,
            ProductSkuId = stockLot.ProductSkuId,
            WarehouseId = stockLot.WarehouseId,
            Quantity = stockLot.Quantity,
            UomId = stockLot.UomId,
            ReceivedDate = stockLot.ReceivedDate,
            ManufactureDate = stockLot.ManufactureDate,
            ExpiryDate = stockLot.ExpiryDate,
            UnitCost = stockLot.UnitCost,
            SourceType = stockLot.SourceType,
            ProductionBatchId = stockLot.ProductionBatchId,
            IsReject = stockLot.IsReject,
            RejectStockId = stockLot.RejectStockId,
            Status = stockLot.Status,
            CreatedAt = stockLot.CreatedAt,
            CreatedBy = stockLot.CreatedBy,
            UpdatedAt = stockLot.UpdatedAt,
            UpdatedBy = stockLot.UpdatedBy
        };
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var stockLot = await _context.StockLots.FindAsync(id);
        if (stockLot == null) return false;

        _context.StockLots.Remove(stockLot);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<AvailableStockDto> GetAvailableStockAsync(string productSkuId, string? warehouseId = null)
    {
        var query = _context.StockLots
            .AsNoTracking()
            .Where(x => x.ProductSkuId == productSkuId 
                     && x.Status == "AVAILABLE"
                     && x.IsReject == false); // ✅ SAFETY: Exclude rejects explicitly

        if (!string.IsNullOrEmpty(warehouseId))
        {
            query = query.Where(x => x.WarehouseId == warehouseId);
        }

        var stockLots = await query.ToListAsync();

        var result = new AvailableStockDto
        {
            ProductSkuId = productSkuId,
            WarehouseId = warehouseId,
            TotalQuantity = stockLots.Sum(x => x.Quantity),
            UomId = stockLots.FirstOrDefault()?.UomId ?? string.Empty,
            LotCount = stockLots.Count,
            OldestLotDate = stockLots.MinBy(x => x.ReceivedDate)?.ReceivedDate,
            NearestExpiryDate = stockLots.Where(x => x.ExpiryDate.HasValue).MinBy(x => x.ExpiryDate)?.ExpiryDate
        };

        return result;
    }

    public async Task<decimal> GetRejectStockAsync(string productSkuId, string? warehouseId = null)
    {
        var query = _context.StockLots
            .AsNoTracking()
            .Where(x => x.ProductSkuId == productSkuId 
                     && x.IsReject == true); // ✅ Count all rejects regardless of status (usually UNAVAILABLE)

        if (!string.IsNullOrEmpty(warehouseId))
        {
            query = query.Where(x => x.WarehouseId == warehouseId);
        }

        var totalReject = await query.SumAsync(x => x.Quantity);
        return totalReject;
    }

    public async Task<List<StockLotDto>> GetExpiringStockAsync(int days = 30)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(days);

        var stockLots = await _context.StockLots
            .AsNoTracking()
            .Where(x => x.ExpiryDate.HasValue &&
                       x.ExpiryDate <= cutoffDate &&
                       x.Status == "AVAILABLE")
            .OrderBy(x => x.ExpiryDate)
            .Select(x => new StockLotDto
            {
                Id = x.Id,
                ProductSkuId = x.ProductSkuId,
                WarehouseId = x.WarehouseId,
                Quantity = x.Quantity,
                UomId = x.UomId,
                ReceivedDate = x.ReceivedDate,
                ManufactureDate = x.ManufactureDate,
                ExpiryDate = x.ExpiryDate,
                UnitCost = x.UnitCost,
                SourceType = x.SourceType,
                ProductionBatchId = x.ProductionBatchId,
                IsReject = x.IsReject,
                RejectStockId = x.RejectStockId,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .ToListAsync();

        return stockLots;
    }

    public async Task<List<StockLotDto>> GetByStatusAsync(string status)
    {
        var stockLots = await _context.StockLots
            .AsNoTracking()
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new StockLotDto
            {
                Id = x.Id,
                ProductSkuId = x.ProductSkuId,
                WarehouseId = x.WarehouseId,
                Quantity = x.Quantity,
                UomId = x.UomId,
                ReceivedDate = x.ReceivedDate,
                ManufactureDate = x.ManufactureDate,
                ExpiryDate = x.ExpiryDate,
                UnitCost = x.UnitCost,
                SourceType = x.SourceType,
                ProductionBatchId = x.ProductionBatchId,
                IsReject = x.IsReject,
                RejectStockId = x.RejectStockId,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .ToListAsync();

        return stockLots;
    }

    /// <summary>
    /// Get available stock quantity for a specific product SKU that belongs to a specific sales order.
    /// This includes:
    /// 1. Stock produced from production orders linked to this sales order
    /// 2. Stock without production batch (purchased stock, available to any order)
    /// </summary>
    public async Task<decimal> GetStockBySalesOrderAsync(string salesOrderId, string productSkuId)
    {
        var totalStock = await _context.StockLots
            .AsNoTracking()
            .Where(sl => sl.ProductSkuId == productSkuId
                      && sl.Status == "AVAILABLE"
                      && sl.IsReject == false
                      && (
                          // Stock produced from this sales order's production orders
                          (sl.ProductionBatch != null 
                           && sl.ProductionBatch.ProductionOrder != null 
                           && sl.ProductionBatch.ProductionOrder.OrderId == salesOrderId)
                          ||
                          // Stock without production batch (purchased stock - shared pool)
                          sl.ProductionBatchId == null
                      ))
            .SumAsync(sl => sl.Quantity);

        return totalStock;
    }

    private string GenerateStockLotId()
    {
        // Generate ID in format: LOT-YYYYMMDD-HHMMSS-XXX
        var now = DateTime.UtcNow;
        var random = new Random().Next(100, 999);
        return $"LOT-{now:yyyyMMdd}-{now:HHmmss}-{random}";
    }

    public async Task<StockLotUpsertResponse> UpsertAsync(StockLotUpsertRequest request)
    {
        // ---------- basic validate ----------
        if (string.IsNullOrWhiteSpace(request.ProductSkuId))
            throw new ArgumentException("ProductSkuId is required");

        if (string.IsNullOrWhiteSpace(request.UomId))
            throw new ArgumentException("UomId is required");

        if (string.IsNullOrWhiteSpace(request.Status))
            throw new ArgumentException("Status is required");

        if (string.IsNullOrWhiteSpace(request.CreatedBy))
            throw new ArgumentException("CreatedBy is required");

        // ---------- optional FK checks (แนะนำให้ทำ) ----------
        var skuExists = await _context.ProductSkus.AsNoTracking().AnyAsync(x => x.Id == request.ProductSkuId);
        if (!skuExists) throw new Exception($"ProductSku not found: {request.ProductSkuId}");

        var uomExists = await _context.UOMs.AsNoTracking().AnyAsync(x => x.Id == request.UomId);
        if (!uomExists) throw new Exception($"UOM not found: {request.UomId}");

        if (!string.IsNullOrWhiteSpace(request.WarehouseId))
        {
            var whExists = await _context.Warehouses.AsNoTracking().AnyAsync(x => x.Id == request.WarehouseId);
            if (!whExists) throw new Exception($"Warehouse not found: {request.WarehouseId}");
        }

        if (!string.IsNullOrWhiteSpace(request.ProductionBatchId))
        {
            var pbExists = await _context.ProductionBatches.AsNoTracking().AnyAsync(x => x.Id == request.ProductionBatchId);
            if (!pbExists) throw new Exception($"ProductionBatch not found: {request.ProductionBatchId}");
        }

        if (!string.IsNullOrWhiteSpace(request.RejectStockId))
        {
            var rjExists = await _context.RejectStocks.AsNoTracking().AnyAsync(x => x.Id == request.RejectStockId);
            if (!rjExists) throw new Exception($"RejectStock not found: {request.RejectStockId}");
        }

        // ---------- match key: product_sku_id + warehouse_id + received_date(day) ----------
        // normalize to UTC date range
        var receivedUtc = request.ReceivedDate.Kind == DateTimeKind.Utc
            ? request.ReceivedDate
            : DateTime.SpecifyKind(request.ReceivedDate, DateTimeKind.Utc);

        var start = receivedUtc.Date;
        var end = start.AddDays(1);

        var existing = await _context.StockLots
            .FirstOrDefaultAsync(x =>
                x.ProductSkuId == request.ProductSkuId &&
                x.WarehouseId == request.WarehouseId &&
                x.ReceivedDate >= start && x.ReceivedDate < end
            );

        if (existing == null)
        {
            // ---------- create ----------
            var now = DateTime.UtcNow;

            var lot = new PCF.API.Models.StockLot
            {
                //Id = Guid.NewGuid().ToString(),
                ProductSkuId = request.ProductSkuId,
                WarehouseId = request.WarehouseId,
                Quantity = request.Quantity,
                UomId = request.UomId,

                ReceivedDate = receivedUtc,
                ManufactureDate = request.ManufactureDate,
                ExpiryDate = request.ExpiryDate,
                UnitCost = request.UnitCost,
                SourceType = request.SourceType,
                ProductionBatchId = request.ProductionBatchId,
                IsReject = request.IsReject ?? false,
                RejectStockId = request.RejectStockId,
                Status = request.Status,

                CreatedAt = now,
                CreatedBy = request.CreatedBy,
                UpdatedAt = now,
                UpdatedBy = request.UpdatedBy
            };

            _context.StockLots.Add(lot);
            await _context.SaveChangesAsync();

            return new StockLotUpsertResponse
            {
                Success = true,
                Action = "created",
                Id = lot.Id
            };
        }
        else
        {
            // ---------- update ----------
            existing.Quantity = request.Quantity;
            existing.UomId = request.UomId;

            // โดยโจทย์ให้แก้ไขข้อมูลเดิม -> อัปเดตฟิลด์ทั้งหมดตาม request
            existing.ManufactureDate = request.ManufactureDate;
            existing.ExpiryDate = request.ExpiryDate;
            existing.UnitCost = request.UnitCost;
            existing.SourceType = request.SourceType;
            existing.ProductionBatchId = request.ProductionBatchId;
            existing.IsReject = request.IsReject ?? existing.IsReject;
            existing.RejectStockId = request.RejectStockId;
            existing.Status = request.Status;

            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = request.UpdatedBy ?? request.CreatedBy;

            await _context.SaveChangesAsync();

            return new StockLotUpsertResponse
            {
                Success = true,
                Action = "updated",
                Id = existing.Id
            };
        }

    }
    public async Task<List<PoReceivedSummaryRowDto>> GetPoReceivedSummaryByReceivedDateAsync(DateTime receivedDate, string? warehouseId = null)
    {
        var dayUtc = DateTime.SpecifyKind(receivedDate.Date, DateTimeKind.Utc);
        var nextDayUtc = dayUtc.AddDays(1);

        // 1) หา PO ของวันที่เดียวกัน (order_date อยู่ในวันนั้น)
        var poQuery = _context.PurchaseOrders
            .AsNoTracking()
            .Where(po => po.OrderDate >= dayUtc && po.OrderDate < nextDayUtc);

        if (!string.IsNullOrWhiteSpace(warehouseId))
            poQuery = poQuery.Where(po => po.WarehouseId == warehouseId);

        var pos = await poQuery
            .OrderBy(po => po.Id)
            .ToListAsync();

        if (pos.Count == 0) return new List<PoReceivedSummaryRowDto>();

        var poIds = pos.Select(x => x.Id).ToList();

        // 2) ดึง PO Lines
        var lines = await _context.PurchaseOrderLines
            .AsNoTracking()
            .Where(l => poIds.Contains(l.PurchaseOrderId))
            .ToListAsync();

        if (lines.Count == 0) return new List<PoReceivedSummaryRowDto>();

        // 3) เตรียม lookup dictionaries จากตารางอื่น ๆ
        var productSkuIds = lines.Select(l => l.ProductSkuId).Distinct().ToList();
        var uomIds = lines.Where(l => !string.IsNullOrWhiteSpace(l.UomId))
                          .Select(l => l.UomId!)
                          .Distinct()
                          .ToList();
        var supplierIds = pos.Select(p => p.SupplierId).Distinct().ToList();
        var warehouseIds = pos.Where(p => !string.IsNullOrWhiteSpace(p.WarehouseId))
                              .Select(p => p.WarehouseId!)
                              .Distinct()
                              .ToList();

        var skuDict = await _context.ProductSkus.AsNoTracking()
            .Where(ps => productSkuIds.Contains(ps.Id))
            .ToDictionaryAsync(ps => ps.Id, ps => ps);

        var uomDict = await _context.UOMs.AsNoTracking()
            .Where(u => uomIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u);

        var supplierDict = await _context.Suppliers.AsNoTracking()
            .Where(s => supplierIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s);

        var whDict = await _context.Warehouses.AsNoTracking()
            .Where(w => warehouseIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, w => w);

        // 4) ยอด "รับในวันนั้น" (อิง stock_lots.received_date)
        var receivedOnDateByPoLine = await (
            from grl in _context.GoodsReceiptLines.AsNoTracking()
            join gr in _context.GoodsReceipts.AsNoTracking() on grl.ReceiptId equals gr.Id
            join sl in _context.StockLots.AsNoTracking() on grl.StockLotId equals sl.Id
            where gr.PurchaseOrderId != null
                  && poIds.Contains(gr.PurchaseOrderId)
                  && sl.ReceivedDate >= dayUtc && sl.ReceivedDate < nextDayUtc
                  && grl.PoLineId != null
            group grl by grl.PoLineId into g
            select new { PoLineId = g.Key!, Qty = g.Sum(x => x.ReceivedQuantity) }
        ).ToDictionaryAsync(x => x.PoLineId, x => x.Qty);

        // เผื่อกรณี grl ไม่มี PoLineId -> fallback group by (PO + ProductSku)
        var receivedOnDateByPoSku = await (
            from grl in _context.GoodsReceiptLines.AsNoTracking()
            join gr in _context.GoodsReceipts.AsNoTracking() on grl.ReceiptId equals gr.Id
            join sl in _context.StockLots.AsNoTracking() on grl.StockLotId equals sl.Id
            where gr.PurchaseOrderId != null
                  && poIds.Contains(gr.PurchaseOrderId)
                  && sl.ReceivedDate >= dayUtc && sl.ReceivedDate < nextDayUtc
                  && grl.PoLineId == null
            group grl by new { gr.PurchaseOrderId, grl.ProductSkuId } into g
            select new { g.Key.PurchaseOrderId, g.Key.ProductSkuId, Qty = g.Sum(x => x.ReceivedQuantity) }
        ).ToListAsync();

        // 5) ยอด "รับสะสมทั้งหมด" ของ PO Line
        var receivedTotalByPoLine = await (
            from grl in _context.GoodsReceiptLines.AsNoTracking()
            join gr in _context.GoodsReceipts.AsNoTracking() on grl.ReceiptId equals gr.Id
            where gr.PurchaseOrderId != null
                  && poIds.Contains(gr.PurchaseOrderId)
                  && grl.PoLineId != null
            group grl by grl.PoLineId into g
            select new { PoLineId = g.Key!, Qty = g.Sum(x => x.ReceivedQuantity) }
        ).ToDictionaryAsync(x => x.PoLineId, x => x.Qty);

        // fallback total by (PO + ProductSku)
        var receivedTotalByPoSku = await (
            from grl in _context.GoodsReceiptLines.AsNoTracking()
            join gr in _context.GoodsReceipts.AsNoTracking() on grl.ReceiptId equals gr.Id
            where gr.PurchaseOrderId != null
                  && poIds.Contains(gr.PurchaseOrderId)
                  && grl.PoLineId == null
            group grl by new { gr.PurchaseOrderId, grl.ProductSkuId } into g
            select new { g.Key.PurchaseOrderId, g.Key.ProductSkuId, Qty = g.Sum(x => x.ReceivedQuantity) }
        ).ToListAsync();

        var poDict = pos.ToDictionary(p => p.Id, p => p);

        var receivedOnDateSkuDict = receivedOnDateByPoSku
            .GroupBy(x => new { x.PurchaseOrderId, x.ProductSkuId })
            .ToDictionary(g => (g.Key.PurchaseOrderId!, g.Key.ProductSkuId),
                          g => g.Sum(x => x.Qty));

        var receivedTotalSkuDict = receivedTotalByPoSku
            .GroupBy(x => new { x.PurchaseOrderId, x.ProductSkuId })
            .ToDictionary(g => (g.Key.PurchaseOrderId!, g.Key.ProductSkuId),
                          g => g.Sum(x => x.Qty));

        // 6) สร้างผลลัพธ์
        var result = new List<PoReceivedSummaryRowDto>(lines.Count);

        foreach (var line in lines)
        {
            var po = poDict[line.PurchaseOrderId];

            skuDict.TryGetValue(line.ProductSkuId, out var sku);

            // ✅ FIX: ไม่ใช้ชื่อ class ตรง ๆ
            var uom = !string.IsNullOrWhiteSpace(line.UomId)
                && uomDict.TryGetValue(line.UomId!, out var _uom)
                ? _uom
                : null;

            var supplier = supplierDict.TryGetValue(po.SupplierId, out var _supplier)
                ? _supplier
                : null;

            var wh = !string.IsNullOrWhiteSpace(po.WarehouseId)
                && whDict.TryGetValue(po.WarehouseId!, out var _wh)
                ? _wh
                : null;

            // ---- received on date ----
            var receivedOnDate = 0m;
            if (!string.IsNullOrWhiteSpace(line.Id) &&
                receivedOnDateByPoLine.TryGetValue(line.Id, out var q1))
            {
                receivedOnDate = q1;
            }
            else if (receivedOnDateSkuDict.TryGetValue((po.Id, line.ProductSkuId), out var q2))
            {
                receivedOnDate = q2;
            }

            // ---- received total ----
            var receivedTotal = 0m;
            if (!string.IsNullOrWhiteSpace(line.Id) &&
                receivedTotalByPoLine.TryGetValue(line.Id, out var t1))
            {
                receivedTotal = t1;
            }
            else if (receivedTotalSkuDict.TryGetValue((po.Id, line.ProductSkuId), out var t2))
            {
                receivedTotal = t2;
            }

            var remaining = line.Quantity - receivedTotal;
            if (remaining < 0) remaining = 0;

            result.Add(new PoReceivedSummaryRowDto
            {
                PurchaseOrderId = po.Id,
                PurchaseOrderNo = po.Id,
                OrderDate = po.OrderDate,

                SupplierId = po.SupplierId,
                SupplierName = supplier?.Name?.Th ?? string.Empty,

                WarehouseId = po.WarehouseId,
                WarehouseName = wh?.Name?.Th ?? string.Empty,

                PurchaseOrderLineId = line.Id,
                ProductSkuId = line.ProductSkuId,
                ProductSkuCode = sku?.SkuCode ?? string.Empty,
                ProductName = sku?.Name?.Th ?? string.Empty,

                UomId = line.UomId,
                UomCode = uom?.Code,

                OrderedQty = line.Quantity,
                ReceivedQtyOnDate = receivedOnDate,
                ReceivedQtyTotal = receivedTotal,
                RemainingQty = remaining
            });
        }
        return result
            .OrderBy(x => x.PurchaseOrderId)
            .ThenBy(x => x.ProductSkuCode)
            .ToList();
    }

    public async Task<List<PoReceiptProductSummaryDto>> GetPoReceiptSummaryAsync(
    DateTime? fromDate,
    DateTime? toDate,
    string? productSkuId = null,
    string? warehouseId = null)
    {
        // 1) Normalize date range (ใช้ OrderDate ของ PO เป็นตัว filter)
        DateTime? fromUtc = fromDate?.Date != null ? DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc) : null;
        DateTime? toUtcExclusive = toDate?.Date != null ? DateTime.SpecifyKind(toDate.Value.Date, DateTimeKind.Utc).AddDays(1) : null;

        var poQuery = _context.PurchaseOrders.AsNoTracking().AsQueryable();

        if (fromUtc != null) poQuery = poQuery.Where(po => po.OrderDate >= fromUtc.Value);
        if (toUtcExclusive != null) poQuery = poQuery.Where(po => po.OrderDate < toUtcExclusive.Value);
        if (!string.IsNullOrWhiteSpace(warehouseId)) poQuery = poQuery.Where(po => po.WarehouseId == warehouseId);

        var pos = await poQuery.OrderByDescending(x => x.OrderDate).ToListAsync();
        if (pos.Count == 0) return new();

        var poIds = pos.Select(x => x.Id).ToList();
        var poDict = pos.ToDictionary(x => x.Id, x => x);

        // 2) รวมยอด OrderedQty จาก PO Lines (Group by PO + ProductSku)
        var poLinesQuery = _context.PurchaseOrderLines.AsNoTracking()
            .Where(l => poIds.Contains(l.PurchaseOrderId));

        if (!string.IsNullOrWhiteSpace(productSkuId))
            poLinesQuery = poLinesQuery.Where(l => l.ProductSkuId == productSkuId);

        var orderedAgg = await poLinesQuery
            .GroupBy(l => new { l.PurchaseOrderId, l.ProductSkuId })
            .Select(g => new
            {
                g.Key.PurchaseOrderId,
                g.Key.ProductSkuId,
                OrderedQty = g.Sum(x => x.Quantity)
            })
            .ToListAsync();

        if (orderedAgg.Count == 0) return new();

        // 3) รวมยอด “รับ” จาก GoodsReceiptLines + GoodsReceipts
        //    - ไม่ filter ด้วย stock_lots.received_date
        //    - เอาวันรับจาก goods_receipts.received_date ถ้ามี ไม่งั้น fallback stock_lots.received_date
        var receivedFlat = await (
            from grl in _context.GoodsReceiptLines.AsNoTracking()
            join gr in _context.GoodsReceipts.AsNoTracking() on grl.ReceiptId equals gr.Id
            join sl in _context.StockLots.AsNoTracking() on grl.StockLotId equals sl.Id into slj
            from sl in slj.DefaultIfEmpty()
            where gr.PurchaseOrderId != null
                  && poIds.Contains(gr.PurchaseOrderId)
                  && (string.IsNullOrWhiteSpace(productSkuId) || grl.ProductSkuId == productSkuId)
            select new
            {
                PurchaseOrderId = gr.PurchaseOrderId!,
                ProductSkuId = grl.ProductSkuId,
                Qty = grl.ReceivedQuantity,
                // เลือกวันที่รับ: รับจากเอกสารก่อน ถ้าไม่มีใช้ lot
                ReceivedDate = sl != null ? sl.ReceivedDate : (DateTime?)null
            }
        ).ToListAsync();

        // ถ้าไม่มี received_date เลย ก็ถือว่าไม่สามารถแจกแจงวันได้ แต่รวมยอดได้
        // (คุณอาจจะบังคับให้ gr.received_date not null ก็ได้)
        var receivedByDateAgg = receivedFlat
            .Where(x => x.ReceivedDate != null)
            .GroupBy(x => new { x.PurchaseOrderId, x.ProductSkuId, Day = x.ReceivedDate!.Value.Date })
            .Select(g => new
            {
                g.Key.PurchaseOrderId,
                g.Key.ProductSkuId,
                ReceivedDate = DateTime.SpecifyKind(g.Key.Day, DateTimeKind.Utc),
                Qty = g.Sum(x => x.Qty)
            })
            .ToList();

        var receivedTotalAgg = receivedFlat
            .GroupBy(x => new { x.PurchaseOrderId, x.ProductSkuId })
            .ToDictionary(
                g => (g.Key.PurchaseOrderId, g.Key.ProductSkuId),
                g => g.Sum(x => x.Qty)
            );

        // 4) lookup ชื่อสินค้า / supplier / warehouse (ใช้ var ไม่อิง type)
        var skuIds = orderedAgg.Select(x => x.ProductSkuId).Distinct().ToList();
        var skuDict = await _context.ProductSkus.AsNoTracking()
            .Where(s => skuIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s);

        var supplierIds = pos.Select(x => x.SupplierId).Distinct().ToList();
        var supplierDict = await _context.Suppliers.AsNoTracking()
            .Where(s => supplierIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s);

        var whIds = pos.Where(x => !string.IsNullOrWhiteSpace(x.WarehouseId)).Select(x => x.WarehouseId!).Distinct().ToList();
        var whDict = await _context.Warehouses.AsNoTracking()
            .Where(w => whIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, w => w);

        // 5) สร้างผลลัพธ์: 1 row = 1 PO + ProductSku
        var result = new List<PoReceiptProductSummaryDto>(orderedAgg.Count);

        foreach (var x in orderedAgg)
        {
            var po = poDict[x.PurchaseOrderId];

            skuDict.TryGetValue(x.ProductSkuId, out var sku);
            supplierDict.TryGetValue(po.SupplierId, out var supplier);
            var wh = (!string.IsNullOrWhiteSpace(po.WarehouseId) && whDict.TryGetValue(po.WarehouseId!, out var _wh)) ? _wh : null;

            var totalReceived = receivedTotalAgg.TryGetValue((x.PurchaseOrderId, x.ProductSkuId), out var rTot) ? rTot : 0m;

            var daily = receivedByDateAgg
                .Where(d => d.PurchaseOrderId == x.PurchaseOrderId && d.ProductSkuId == x.ProductSkuId)
                .OrderBy(d => d.ReceivedDate)
                .Select(d => new PoReceiptDailyQtyDto
                {
                    ReceivedDate = d.ReceivedDate,
                    Quantity = d.Qty
                })
                .ToList();

            result.Add(new PoReceiptProductSummaryDto
            {
                PurchaseOrderId = po.Id,
                PurchaseOrderNo = po.Id,
                OrderDate = po.OrderDate,

                SupplierId = po.SupplierId,
                SupplierName = supplier?.Name?.Th ?? string.Empty,

                WarehouseId = po.WarehouseId,
                WarehouseName = wh?.Name?.Th ?? string.Empty,

                ProductSkuId = x.ProductSkuId,
                ProductSkuCode = sku?.SkuCode ?? string.Empty,
                ProductName = sku?.Name?.Th ?? string.Empty,

                OrderedQty = x.OrderedQty,
                ReceivedQtyTotal = totalReceived,
                ReceivedByDates = daily
            });
        }

        return result
            .OrderByDescending(r => r.OrderDate)
            .ThenBy(r => r.PurchaseOrderId)
            .ThenBy(r => r.ProductSkuCode)
            .ToList();
    }

    /// <summary>
    /// Get total delivered quantity for a specific product SKU in a sales order.
    /// This sums OrderedQuantity from DeliveryOrderLines where the DeliveryOrder
    /// is linked to the given SalesOrderId.
    /// </summary>
    public async Task<decimal> GetDeliveredBySalesOrderAsync(string salesOrderId, string productSkuId)
    {
        var totalDelivered = await _context.DeliveryOrderLines
            .AsNoTracking()
            .Include(dol => dol.DeliveryOrder)
            .Where(dol => dol.ProductSkuId == productSkuId
                       && dol.DeliveryOrder != null
                       && dol.DeliveryOrder.SalesOrderId == salesOrderId)
            .SumAsync(dol => dol.OrderedQuantity);

        return totalDelivered;
    }

}