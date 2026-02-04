using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.ProductionBatch.Dtos;

namespace PCF.API.Modules.ProductionBatch.Services;

public class ProductionBatchService : IProductionBatchService
{
    private readonly PCFDbContext _context;

    public ProductionBatchService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<List<ProductionBatchDto>> GetAllAsync()
    {
        var batches = await _context.ProductionBatches
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ProductionBatchDto
            {
                Id = x.Id,
                ProductionOrderId = x.ProductionOrderId,
                ProductionDate = x.ProductionDate,
                ProducedQuantity = x.ProducedQuantity,
                GoodQuantity = x.GoodQuantity,
                RejectQuantity = x.RejectQuantity,
                FailQuantity = x.FailQuantity,
                ProducedBy = x.ProducedBy,
                Supervisor = x.Supervisor,
                Status = x.Status,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .ToListAsync();

        return batches;
    }

    public async Task<ProductionBatchDto?> GetByIdAsync(string id)
    {
        var batch = await _context.ProductionBatches
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new ProductionBatchDto
            {
                Id = x.Id,
                ProductionOrderId = x.ProductionOrderId,
                ProductionDate = x.ProductionDate,
                ProducedQuantity = x.ProducedQuantity,
                GoodQuantity = x.GoodQuantity,
                RejectQuantity = x.RejectQuantity,
                FailQuantity = x.FailQuantity,
                ProducedBy = x.ProducedBy,
                Supervisor = x.Supervisor,
                Status = x.Status,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .FirstOrDefaultAsync();

        return batch;
    }

    public async Task<List<ProductionBatchDto>> GetByProductionOrderIdAsync(string productionOrderId)
    {
        var batches = await _context.ProductionBatches
            .AsNoTracking()
            .Where(x => x.ProductionOrderId == productionOrderId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ProductionBatchDto
            {
                Id = x.Id,
                ProductionOrderId = x.ProductionOrderId,
                ProductionDate = x.ProductionDate,
                ProducedQuantity = x.ProducedQuantity,
                GoodQuantity = x.GoodQuantity,
                RejectQuantity = x.RejectQuantity,
                FailQuantity = x.FailQuantity,
                ProducedBy = x.ProducedBy,
                Supervisor = x.Supervisor,
                Status = x.Status,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy
            })
            .ToListAsync();

        return batches;
    }

    public async Task<ProductionBatchDto> CreateAsync(CreateProductionBatchDto dto, string? userId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // ดึง Production Order เพื่อเช็คและอัพเดท status
            var productionOrder = await _context.ProductionOrders
                .FirstOrDefaultAsync(x => x.Id == dto.ProductionOrderId);

            if (productionOrder == null)
            {
                throw new Exception($"Production Order {dto.ProductionOrderId} not found");
            }

            // สร้าง Production Batch
            var batch = new Models.ProductionBatch
            {
                Id = null!, // Let DB auto-generate
                ProductionOrderId = dto.ProductionOrderId,
                ProductionDate = dto.ProductionDate,
                ProducedQuantity = dto.ProducedQuantity,
                GoodQuantity = dto.GoodQuantity,
                RejectQuantity = dto.RejectQuantity,
                FailQuantity = dto.FailQuantity,
                ProducedBy = dto.ProducedBy ?? userId,
                Supervisor = dto.Supervisor,
                Status = "COMPLETED",
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = userId
            };

            _context.ProductionBatches.Add(batch);

            // บันทึก StockMove สำหรับสินค้าที่ผลิตได้ (MoveTypeId = "2")
            var stockMove = new Models.StockMove
            {
                MoveTypeId = "2", // รับเข้าจากการผลิต
                ProductSkuId = productionOrder.ProductSkuId,
                StockLotId = null, // จะต้องสร้าง StockLot ใหม่ภายหลัง หรือระบุ StockLot ที่รับเข้า
                FromWarehouseId = null, // ไม่มีคลังต้นทาง (ผลิตขึ้นมาใหม่)
                ToWarehouseId = null, // TODO: ควรระบุคลังที่รับสินค้าเข้า
                Quantity = dto.GoodQuantity, // ใช้จำนวนที่ผ่าน QC แล้ว
                UnitCost = null, // TODO: คำนวณต้นทุนการผลิต
                UomId = productionOrder.UomId,
                MoveDate = dto.ProductionDate,
                ReferenceType = "PRODUCTION_BATCH",
                ReferenceId = batch.Id,
                Notes = $"Production completed - Good: {dto.GoodQuantity}, Reject: {dto.RejectQuantity}, Fail: {dto.FailQuantity}",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = userId
            };

            _context.StockMoves.Add(stockMove);

            // คำนวณจำนวนที่ผลิตไปแล้วทั้งหมด (รวม batch นี้)
            var totalProduced = await _context.ProductionBatches
                .Where(x => x.ProductionOrderId == dto.ProductionOrderId)
                .SumAsync(x => x.ProducedQuantity);
            
            totalProduced += dto.ProducedQuantity; // เพิ่ม batch ใหม่

            // อัพเดท status ของ Production Order
            if (totalProduced >= productionOrder.TargetQuantity)
            {
                // ผลิตครบแล้ว
                productionOrder.Status = "COMPLETED";
            }
            else
            {
                // ยังผลิตไม่ครบ
                productionOrder.Status = "IN_PROGRESS";
            }

            productionOrder.UpdatedAt = DateTime.UtcNow;
            productionOrder.UpdatedBy = userId;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // ดึงข้อมูลที่สร้างเสร็จแล้ว
            return await GetByIdAsync(batch.Id) 
                ?? throw new Exception("Failed to retrieve created batch");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ProductionBatchDto> UpdateQCQuantitiesAsync(string batchId, UpdateProductionBatchQCDto dto, string? userId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // ดึง Production Batch
            var batch = await _context.ProductionBatches
                .Include(b => b.ProductionOrder)
                .FirstOrDefaultAsync(x => x.Id == batchId);

            if (batch == null)
            {
                throw new Exception($"Production Batch {batchId} not found");
            }

            // ตรวจสอบว่าผลรวมของ QC ต้องเท่ากับจำนวนที่ผลิต
            var totalQC = dto.GoodQuantity + dto.RejectQuantity + dto.FailQuantity;
            if (totalQC != batch.ProducedQuantity)
            {
                throw new Exception($"Total QC quantities ({totalQC}) must equal produced quantity ({batch.ProducedQuantity})");
            }

            // อัปเดต QC quantities
            batch.GoodQuantity = dto.GoodQuantity;
            batch.RejectQuantity = dto.RejectQuantity;
            batch.FailQuantity = dto.FailQuantity;
            batch.Status = "QC_COMPLETED";
            batch.Notes = string.IsNullOrEmpty(dto.Notes) 
                ? batch.Notes 
                : $"{batch.Notes}\nQC: {dto.Notes}";
            batch.UpdatedAt = DateTime.UtcNow;
            batch.UpdatedBy = dto.QCBy ?? userId;

            // Ensure Production Order is loaded
            var productionOrder = batch.ProductionOrder;
            if (productionOrder == null)
            {
               throw new Exception($"Production Order not found for batch {batchId}");
            }

            // 0. Create Quality Inspection Record
            var inspection = new Models.QualityInspection
            {
                // Id generated by DB Trigger
                ProductionBatchId = batchId,
                InspectionDate = DateTime.UtcNow,
                InspectedQuantity = totalQC,
                PassedQuantity = dto.GoodQuantity,
                FailedQuantity = dto.RejectQuantity + dto.FailQuantity,
                InspectorId = dto.QCBy ?? userId,
                Status = dto.RejectQuantity == totalQC ? "REJECTED" : "APPROVED",
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = userId
            };
            
            _context.QualityInspections.Add(inspection);

            // 1. Goods (Good Quantity)
            if (dto.GoodQuantity > 0)
            {
                var stockLot = new Models.StockLot
                {
                    ProductSkuId = productionOrder.ProductSkuId,
                    Quantity = dto.GoodQuantity,
                    UomId = productionOrder.UomId,
                    ReceivedDate = DateTime.UtcNow,
                    ManufactureDate = batch.ProductionDate,
                    ExpiryDate = batch.ProductionDate.AddYears(1), // default 1 ปี
                    SourceType = "PRODUCTION",
                    Status = "AVAILABLE",
                    ProductionBatchId = batchId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userId,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = userId
                };

                _context.StockLots.Add(stockLot);

                // สร้าง StockMove สำหรับการเพิ่มสินค้าเข้า stock
                var stockMove = new Models.StockMove
                {
                    MoveTypeId = "2", // รับเข้าจากการผลิต
                    ProductSkuId = productionOrder.ProductSkuId,
                    StockLot = stockLot, // ✅ Use Navigation
                    FromWarehouseId = null,
                    ToWarehouseId = null, // TODO: ระบุคลังที่รับสินค้า
                    Quantity = dto.GoodQuantity,
                    UnitCost = null,
                    UomId = productionOrder.UomId,
                    MoveDate = DateTime.UtcNow,
                    ReferenceType = "PRODUCTION_QC",
                    ReferenceId = batchId,
                    Notes = $"QC Passed - Good: {dto.GoodQuantity}, Reject: {dto.RejectQuantity}, Fail: {dto.FailQuantity}",
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userId,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = userId
                };

                _context.StockMoves.Add(stockMove);
            }

            // 2. Rejects (Reject Quantity) - ✅ NEW LOGIC
            // Insert into reject_stocks and stock_lots (IsReject=true) but Status=UNAVAILABLE
            if (dto.RejectQuantity > 0) 
            {
                // ✅ Resolve Parent Product ID for FK constraint (fk_reject_stocks_product maps to products table)
                var productSkuInfo = await _context.ProductSkus
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == productionOrder.ProductSkuId);
                
                // If not found (shouldn't happen), prevent crash by using skuId but it will likely fail FK anyway if table strictly enforces product_id
                var parentProductId = productSkuInfo?.ProductId ?? productionOrder.ProductSkuId;

                // A. Create RejectStock
                var rejectStock = new Models.RejectStock
                {
                    // Id generated by DB Trigger
                    ProductId = parentProductId,         // ✅ Parent Product ID
                    ProductSkuId = productionOrder.ProductSkuId, // ✅ Variant Product SKU ID
                    ProductionBatchId = batchId,
                    QualityInspection = inspection,      // ✅ Use Navigation
                    Quantity = dto.RejectQuantity,
                    Status = "UNAVAILABLE", 
                    StoredDate = DateTime.UtcNow,
                    Notes = dto.Notes,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userId, 
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = userId
                };
                
                _context.RejectStocks.Add(rejectStock);

                // B. Create StockLot (IsReject=true)
                var rejectLot = new Models.StockLot
                {
                    ProductSkuId = productionOrder.ProductSkuId,
                    Quantity = dto.RejectQuantity,
                    UomId = productionOrder.UomId,
                    ReceivedDate = DateTime.UtcNow,
                    ManufactureDate = batch.ProductionDate,
                    ExpiryDate = batch.ProductionDate.AddYears(1), 
                    SourceType = "PRODUCTION",
                    Status = "UNAVAILABLE", // Rejected items are not available for regular sales
                    ProductionBatchId = batchId,
                    IsReject = true,        // ✅ Flag as Reject
                    RejectStock = rejectStock, // ✅ Use Navigation
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userId,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = userId
                };

                _context.StockLots.Add(rejectLot);

                // C. Create StockMove for Reject (Optional but good for tracking)
                var rejectMove = new Models.StockMove
                {
                    MoveTypeId = "2", // Incoming
                    ProductSkuId = productionOrder.ProductSkuId,
                    StockLot = rejectLot, // ✅ Use Navigation
                    FromWarehouseId = null,
                    ToWarehouseId = null, 
                    Quantity = dto.RejectQuantity,
                    UnitCost = null,
                    UomId = productionOrder.UomId,
                    MoveDate = DateTime.UtcNow,
                    ReferenceType = "PRODUCTION_QC_REJECT",
                    ReferenceId = batchId,
                    Notes = $"QC Rejected - Qty: {dto.RejectQuantity}",
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userId,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = userId
                };

                _context.StockMoves.Add(rejectMove);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await GetByIdAsync(batchId) 
                ?? throw new Exception("Failed to retrieve updated batch");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
