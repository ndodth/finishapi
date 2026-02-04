using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.DeliveryOrder.Dtos;
using PCF.API.Modules.StockMove.Services;

namespace PCF.API.Modules.DeliveryOrder.Services;

public class DeliveryOrderService : IDeliveryOrderService
{
    private readonly PCFDbContext _context;
    private readonly IStockMoveService _stockMoveService;

    public DeliveryOrderService(PCFDbContext context, IStockMoveService stockMoveService)
    {
        _context = context;
        _stockMoveService = stockMoveService;
    }

    public async Task<IEnumerable<DeliveryOrderDto>> GetAllAsync()
    {
        var orders = await _context.DeliveryOrders
            .Include(x => x.DeliveryOrderLines)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<DeliveryOrderDto?> GetByIdAsync(string id)
    {
        var order = await _context.DeliveryOrders
            .Include(x => x.DeliveryOrderLines)
            .FirstOrDefaultAsync(x => x.Id == id);

        return order == null ? null : MapToDto(order);
    }

    public async Task<IEnumerable<DeliveryOrderDto>> GetByCustomerBranchIdAsync(string customerBranchId)
    {
        var orders = await _context.DeliveryOrders
            .Include(x => x.DeliveryOrderLines)
            .Where(x => x.CustomerBranchId == customerBranchId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<IEnumerable<DeliveryOrderDto>> GetByStatusAsync(string status)
    {
        var orders = await _context.DeliveryOrders
            .Include(x => x.DeliveryOrderLines)
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<IEnumerable<DeliveryOrderDto>> GetByProductionBatchIdAsync(string productionBatchId)
    {
        var orders = await _context.DeliveryOrders
            .Include(x => x.DeliveryOrderLines)
            .Where(x => x.DeliveryOrderLines.Any(l => l.ProductionBatchId == productionBatchId))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<DeliveryOrderDto> CreateAsync(CreateDeliveryOrderDto dto, string? userId = null)
    {
        var now = DateTime.UtcNow;

        // Generate ID
        var orderId = $"DO-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var order = new Models.DeliveryOrder
        {
            Id = orderId,
            DeliveryDate = dto.DeliveryDate,
            PlannedTime = dto.PlannedTime,
            CustomerBranchId = dto.CustomerBranchId,
            DeliveryAddress = dto.DeliveryAddress,
            DriverId = dto.DriverId,
            VehicleNo = dto.VehicleNo,
            Status = "DELIVERED",
            Notes = dto.Notes,
            CreatedAt = now,
            CreatedBy = userId,
            UpdatedAt = now,
            UpdatedBy = userId
        };

        _context.DeliveryOrders.Add(order);

        // Create lines
        foreach (var lineDto in dto.Lines)
        {
            var lineId = $"DOL-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
            var line = new DeliveryOrderLine
            {
                Id = lineId,
                DeliveryOrderId = orderId,
                ProductSkuId = lineDto.ProductSkuId,
                ProductionBatchId = lineDto.ProductionBatchId,
                OrderedQuantity = lineDto.OrderedQuantity,
                DeliveredQuantity = 0, // ยังไม่ได้ส่ง
                UomId = lineDto.UomId,
                Notes = lineDto.Notes,
                CreatedAt = now,
                CreatedBy = userId
            };

            _context.DeliveryOrderLines.Add(line);
        }

        await _context.SaveChangesAsync();

        // Fetch back with lines
        return (await GetByIdAsync(orderId))!;
    }

    public async Task<DeliveryOrderDto?> UpdateAsync(string id, UpdateDeliveryOrderDto dto, string? userId = null)
    {
        var order = await _context.DeliveryOrders.FindAsync(id);
        if (order == null) return null;

        if (dto.DeliveryDate.HasValue) order.DeliveryDate = dto.DeliveryDate.Value;
        if (dto.PlannedTime.HasValue) order.PlannedTime = dto.PlannedTime.Value;
        if (dto.ActualTime.HasValue) order.ActualTime = dto.ActualTime.Value;
        if (dto.DeliveryAddress != null) order.DeliveryAddress = dto.DeliveryAddress;
        if (dto.DriverId != null) order.DriverId = dto.DriverId;
        if (dto.VehicleNo != null) order.VehicleNo = dto.VehicleNo;
        if (dto.Notes != null) order.Notes = dto.Notes;

        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<DeliveryOrderDto?> UpdateStatusAsync(string id, string status, string? userId = null)
    {
        var order = await _context.DeliveryOrders.FindAsync(id);
        if (order == null) return null;

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = userId;

        // ถ้าสถานะเป็น DELIVERED ให้บันทึกเวลาจริง
        if (status == "DELIVERED")
        {
            order.ActualTime = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var order = await _context.DeliveryOrders
            .Include(x => x.DeliveryOrderLines)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (order == null) return false;

        // Remove lines first
        _context.DeliveryOrderLines.RemoveRange(order.DeliveryOrderLines);
        _context.DeliveryOrders.Remove(order);

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<MultiBranchDeliveryResultDto> CreateMultiBranchDeliveryAsync(
        CreateMultiBranchDeliveryDto dto,
        string? userId = null)
    {
        var result = new MultiBranchDeliveryResultDto();
        var now = DateTime.UtcNow;
        var productionOrderIds = new HashSet<string>();

        // ใช้ transaction เพื่อให้ทุกอย่างสำเร็จหรือ rollback พร้อมกัน
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            // 1. สร้าง Delivery Order สำหรับแต่ละสาขา
            foreach (var branchDelivery in dto.BranchDeliveries)
            {
                if (branchDelivery.Lines.Count == 0) continue;

                var orderId = $"DO-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

                var order = new Models.DeliveryOrder
                {
                    Id = orderId,
                    DeliveryDate = dto.DeliveryDate,
                    CustomerBranchId = branchDelivery.CustomerBranchId,
                    DeliveryAddress = branchDelivery.DeliveryAddress,
                    Status = "DELIVERED",
                    SalesOrderId = dto.SalesOrderId,
                    Notes = dto.Notes,
                    CreatedAt = now,
                    CreatedBy = userId,
                    UpdatedAt = now,
                    UpdatedBy = userId
                };

                _context.DeliveryOrders.Add(order);

                // สร้าง lines และจัดการ stock
                foreach (var lineDto in branchDelivery.Lines)
                {
                    var lineId = $"DOL-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
                    var line = new DeliveryOrderLine
                    {
                        Id = lineId,
                        DeliveryOrderId = orderId,
                        ProductSkuId = lineDto.ProductSkuId,
                        ProductionBatchId = lineDto.ProductionBatchId,
                        OrderedQuantity = lineDto.OrderedQuantity,
                        DeliveredQuantity = 0,
                        UomId = lineDto.UomId,
                        Notes = lineDto.Notes,
                        CreatedAt = now,
                        CreatedBy = userId
                    };

                    _context.DeliveryOrderLines.Add(line);

                    // 2. ตัด StockLot และสร้าง StockMove
                    // ถ้าไม่มี StockLotId หรือ lot เดียวไม่พอ ให้หา stock lots แบบ FIFO
                    var stockLotsToProcess = new List<(Models.StockLot lot, decimal quantity)>();
                    var remainingQty = lineDto.OrderedQuantity;

                    // ถ้ามี StockLotId ให้ลองใช้ก่อน
                    if (!string.IsNullOrEmpty(lineDto.StockLotId))
                    {
                        var stockLot = await _context.StockLots.FindAsync(lineDto.StockLotId);
                        if (stockLot != null && stockLot.Quantity > 0 && stockLot.Status == "AVAILABLE")
                        {
                            var qtyToDeduct = Math.Min(stockLot.Quantity, remainingQty);
                            stockLotsToProcess.Add((stockLot, qtyToDeduct));
                            remainingQty -= qtyToDeduct;
                        }
                    }

                    // ถ้ายังไม่ครบ ให้หา lot อื่น ๆ แบบ FIFO
                    if (remainingQty > 0)
                    {
                        var availableLots = await _context.StockLots
                            .Where(sl => sl.ProductSkuId == lineDto.ProductSkuId 
                                      && sl.Status == "AVAILABLE"
                                      && sl.Quantity > 0
                                      && (string.IsNullOrEmpty(lineDto.StockLotId) || sl.Id != lineDto.StockLotId)) // ไม่เอา lot เดิมซ้ำ
                            .Include(sl => sl.ProductionBatch)
                                .ThenInclude(pb => pb.ProductionOrder)
                            .ToListAsync();

                        // Prioritize: 
                        // 1. Stock produced for this specific Sales Order (if SalesOrderId matches)
                        // 2. FIFO (ReceivedDate)
                        availableLots = availableLots
                            .OrderByDescending(sl => sl.ProductionBatch?.ProductionOrder?.OrderId == dto.SalesOrderId) // True comes first
                            .ThenBy(sl => sl.ReceivedDate)
                            .ToList();

                        foreach (var lot in availableLots)
                        {
                            if (remainingQty <= 0) break;

                            var qtyToDeduct = Math.Min(lot.Quantity, remainingQty);
                            stockLotsToProcess.Add((lot, qtyToDeduct));
                            remainingQty -= qtyToDeduct;
                        }
                    }

                    if (remainingQty > 0)
                    {
                        throw new InvalidOperationException($"ไม่มี stock เพียงพอสำหรับ {lineDto.ProductSkuId} (ขาด {remainingQty})");
                    }

                    // ตัด stock และสร้าง stock move สำหรับแต่ละ lot
                    foreach (var (lot, qtyToDeduct) in stockLotsToProcess)
                    {
                        // ตัดจำนวนจาก StockLot
                        lot.Quantity -= qtyToDeduct;
                        if (lot.Quantity == 0)
                        {
                            lot.Status = "CONSUMED";
                        }
                        lot.UpdatedAt = now;
                        lot.UpdatedBy = userId;

                        // สร้าง StockMove
                        var fromWarehouseId = lineDto.FromWarehouseId ?? lot.WarehouseId;
                        
                        var stockMove = await _stockMoveService.CreateDeliveryOutMoveAsync(
                            lineDto.ProductSkuId,
                            lot.Id,
                            fromWarehouseId,
                            qtyToDeduct,
                            lineDto.UomId,
                            orderId,
                            userId);

                        result.StockMoveIds.Add(stockMove.Id);
                    }

                    // เก็บ ProductionOrderId สำหรับอัพเดทสถานะทีหลัง
                    if (!string.IsNullOrEmpty(lineDto.ProductionOrderId))
                    {
                        productionOrderIds.Add(lineDto.ProductionOrderId);
                    }
                }

                await _context.SaveChangesAsync();
                var createdOrder = await GetByIdAsync(orderId);
                if (createdOrder != null)
                {
                    result.DeliveryOrders.Add(createdOrder);
                    result.CreatedCount++;
                }
            }

            // 3. อัพเดท Production Orders เป็น COMPLETED
            foreach (var productionOrderId in productionOrderIds)
            {
                var productionOrder = await _context.ProductionOrders.FindAsync(productionOrderId);
                if (productionOrder != null && productionOrder.Status != "COMPLETED")
                {
                    productionOrder.Status = "COMPLETED";
                    productionOrder.UpdatedAt = now;
                    productionOrder.UpdatedBy = userId;
                    result.CompletedProductionOrderIds.Add(productionOrderId);
                }
            }

            // บันทึกข้อมูล DeliveryOrder และ StockMove ลง DB ก่อน เพื่อให้ Query ด้านล่างมองเห็นข้อมูลใหม่
            await _context.SaveChangesAsync();

            // 4. อัพเดท SalesOrder เป็น COMPLETED (ถ้ามี)
            if (!string.IsNullOrEmpty(dto.SalesOrderId))
            {
                var salesOrder = await _context.SalesOrders
                    .Include(so => so.SalesOrderLines)
                    .FirstOrDefaultAsync(so => so.Id == dto.SalesOrderId);
                    
                if (salesOrder != null && salesOrder.Status != "COMPLETED")
                {
                    var shouldComplete = false;

                    // ถ้า ForceComplete ให้ปิดงานเลยทันที
                    if (dto.ForceComplete)
                    {
                         shouldComplete = true;

                         // ปิด Production Orders ที่เหลือทั้งหมดด้วย
                         var pendingProductionOrders = await _context.ProductionOrders
                            .Where(po => po.OrderId == dto.SalesOrderId && po.Status != "COMPLETED")
                            .ToListAsync();

                         foreach (var po in pendingProductionOrders)
                         {
                            po.Status = "COMPLETED";
                            po.UpdatedAt = now;
                            po.Notes = (po.Notes ?? "") + " (Auto-closed by Delivery)";
                            if(!result.CompletedProductionOrderIds.Contains(po.Id)) {
                                result.CompletedProductionOrderIds.Add(po.Id);
                            }
                         }
                    }
                    else 
                    {
                        // ✅ เช็คว่าส่งครบทุก line แล้วหรือยัง โดยดูจาก DeliveryOrder ที่ผูกกับ SalesOrder นี้
                        var deliveredByProduct = await _context.DeliveryOrderLines
                            .Include(dol => dol.DeliveryOrder)
                            .Where(dol => dol.DeliveryOrder != null 
                                    && dol.DeliveryOrder.SalesOrderId == dto.SalesOrderId)
                            .GroupBy(dol => dol.ProductSkuId)
                            .Select(g => new
                            {
                                ProductSkuId = g.Key,
                                TotalDelivered = g.Sum(x => x.OrderedQuantity)
                            })
                            .ToListAsync();

                        var allLinesComplete = true;
                        foreach (var sol in salesOrder.SalesOrderLines)
                        {
                            var delivered = deliveredByProduct.FirstOrDefault(d => d.ProductSkuId == sol.ProductSkuId);
                            var totalDelivered = delivered?.TotalDelivered ?? 0;
                            
                            if (totalDelivered < sol.Quantity)
                            {
                                allLinesComplete = false;
                                break;
                            }
                        }
                        shouldComplete = allLinesComplete;
                    }

                    // เปลี่ยนเป็น COMPLETED
                    if (shouldComplete)
                    {
                        salesOrder.Status = "COMPLETED";
                        salesOrder.UpdatedAt = now;
                        // Force entity state to Modified to ensure update
                        _context.Entry(salesOrder).State = EntityState.Modified;
                        result.SalesOrderCompleted = true;
                    }
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static DeliveryOrderDto MapToDto(Models.DeliveryOrder order)
    {
        return new DeliveryOrderDto
        {
            Id = order.Id,
            DeliveryDate = order.DeliveryDate,
            PlannedTime = order.PlannedTime,
            ActualTime = order.ActualTime,
            CustomerBranchId = order.CustomerBranchId,
            DeliveryAddress = order.DeliveryAddress,
            DriverId = order.DriverId,
            VehicleNo = order.VehicleNo,
            Status = order.Status,
            Notes = order.Notes,
            CreatedAt = order.CreatedAt,
            CreatedBy = order.CreatedBy,
            UpdatedAt = order.UpdatedAt,
            UpdatedBy = order.UpdatedBy,
            DeliveryOrderLines = order.DeliveryOrderLines.Select(l => new DeliveryOrderLineDto
            {
                Id = l.Id,
                DeliveryOrderId = l.DeliveryOrderId,
                ProductSkuId = l.ProductSkuId,
                ProductionBatchId = l.ProductionBatchId,
                OrderedQuantity = l.OrderedQuantity,
                DeliveredQuantity = l.DeliveredQuantity,
                UomId = l.UomId,
                Notes = l.Notes,
                CreatedAt = l.CreatedAt,
                CreatedBy = l.CreatedBy
            }).ToList()
        };
    }
}
