using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.MaterialRequisition.Dtos;
using PCF.API.Utils;

namespace PCF.API.Modules.MaterialRequisition.Services;

public class MaterialRequisitionService : IMaterialRequisitionService
{
    private readonly PCFDbContext _context;
    private readonly IUomConversionService _uomConversionService;

    public MaterialRequisitionService(PCFDbContext context, IUomConversionService uomConversionService)
    {
        _context = context;
        _uomConversionService = uomConversionService;
    }

    public async Task<List<MaterialRequisitionDto>> GetAllAsync()
    {
        var requisitions = await _context.MaterialRequisitions
            .AsNoTracking()
            .Include(x => x.MaterialRequisitionLines)
            .AsNoTracking()
            .Include(x => x.MaterialRequisitionLines)
            // ✅ Sort by Sales Order's creation date (Oldest First)
            .Include(x => x.ProductionOrder)
                .ThenInclude(po => po.SalesOrder)
            .OrderBy(x => x.ProductionOrder.SalesOrder.CreatedAt)
            .ThenBy(x => x.CreatedAt) // Fallback to requisition creation date
            .Select(x => new MaterialRequisitionDto
            {
                Id = x.Id,
                ProductionOrderId = x.ProductionOrderId,
                RequisitionDate = x.RequisitionDate,
                Quantity = x.Quantity,
                UomId = x.UomId,
                RequestedBy = x.RequestedBy,
                WarehouseId = x.WarehouseId,
                Status = x.Status,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy,
                Lines = x.MaterialRequisitionLines.Select(l => new MaterialRequisitionLineDto
                {
                    Id = l.Id,
                    RequisitionId = l.RequisitionId,
                    ProductSkuId = l.ProductSkuId,
                    UomId = l.UomId,
                    Quantity = l.Quantity,
                    RequisitionBy = l.RequisitionBy,
                    StockLotId = l.StockLotId,
                    CreatedAt = l.CreatedAt,
                    CreatedBy = l.CreatedBy
                }).ToList()
            })
            .ToListAsync();

        return requisitions;
    }

    public async Task<MaterialRequisitionDto?> GetByIdAsync(string id)
    {
        var requisition = await _context.MaterialRequisitions
            .AsNoTracking()
            .Include(x => x.MaterialRequisitionLines)
            .Where(x => x.Id == id)
            .Select(x => new MaterialRequisitionDto
            {
                Id = x.Id,
                ProductionOrderId = x.ProductionOrderId,
                RequisitionDate = x.RequisitionDate,
                Quantity = x.Quantity,
                UomId = x.UomId,
                RequestedBy = x.RequestedBy,
                WarehouseId = x.WarehouseId,
                Status = x.Status,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy,
                Lines = x.MaterialRequisitionLines.Select(l => new MaterialRequisitionLineDto
                {
                    Id = l.Id,
                    RequisitionId = l.RequisitionId,
                    ProductSkuId = l.ProductSkuId,
                    UomId = l.UomId,
                    Quantity = l.Quantity,
                    RequisitionBy = l.RequisitionBy,
                    StockLotId = l.StockLotId,
                    CreatedAt = l.CreatedAt,
                    CreatedBy = l.CreatedBy
                }).ToList()
            })
            .FirstOrDefaultAsync();

        return requisition;
    }

    public async Task<List<MaterialRequisitionDto>> GetByProductionOrderIdAsync(string productionOrderId)
    {
        var requisitions = await _context.MaterialRequisitions
            .AsNoTracking()
            .Include(x => x.MaterialRequisitionLines)
            .Where(x => x.ProductionOrderId == productionOrderId)
            .Include(x => x.ProductionOrder)
                .ThenInclude(po => po.SalesOrder)
            .Where(x => x.ProductionOrderId == productionOrderId)
            // ✅ Sort by Sales Order's creation date (Oldest First)
            .OrderBy(x => x.ProductionOrder.SalesOrder.CreatedAt)
            .ThenBy(x => x.CreatedAt)
            .Select(x => new MaterialRequisitionDto
            {
                Id = x.Id,
                ProductionOrderId = x.ProductionOrderId,
                RequisitionDate = x.RequisitionDate,
                Quantity = x.Quantity,
                UomId = x.UomId,
                RequestedBy = x.RequestedBy,
                WarehouseId = x.WarehouseId,
                Status = x.Status,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                CreatedBy = x.CreatedBy,
                UpdatedAt = x.UpdatedAt,
                UpdatedBy = x.UpdatedBy,
                Lines = x.MaterialRequisitionLines.Select(l => new MaterialRequisitionLineDto
                {
                    Id = l.Id,
                    RequisitionId = l.RequisitionId,
                    ProductSkuId = l.ProductSkuId,
                    UomId = l.UomId,
                    Quantity = l.Quantity,
                    RequisitionBy = l.RequisitionBy,
                    StockLotId = l.StockLotId,
                    CreatedAt = l.CreatedAt,
                    CreatedBy = l.CreatedBy
                }).ToList()
            })
            .ToListAsync();

        return requisitions;
    }

    public async Task<MaterialRequisitionDto> CreateAsync(CreateMaterialRequisitionDto dto, string? userId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // คำนวณ Quantity รวมจาก Lines
            var totalQuantity = dto.Lines.Sum(l => l.Quantity);

            // ดึง UomId จาก line แรกที่มีค่า
            var firstUomId = dto.Lines.FirstOrDefault()?.UomId;
            if (string.IsNullOrEmpty(firstUomId))
            {
                throw new Exception("UomId is required in at least one line");
            }

            // ตรวจสอบว่า UomId มีอยู่ใน database
            var uomExists = await _context.UOMs.AnyAsync(u => u.Id == firstUomId);
            if (!uomExists)
            {
                throw new Exception($"UOM {firstUomId} does not exist");
            }

            // สร้าง Material Requisition
            var requisition = new Models.MaterialRequisition
            {
                ProductionOrderId = dto.ProductionOrderId,
                RequisitionDate = dto.RequisitionDate,
                Quantity = totalQuantity,
                UomId = firstUomId,
                RequestedBy = dto.RequestedBy ?? userId,
                Status = "PENDING",
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = userId
            };

            _context.MaterialRequisitions.Add(requisition);
            await _context.SaveChangesAsync();

            // สร้าง Lines และหัก Stock
            foreach (var lineDto in dto.Lines)
            {
                var line = new Models.MaterialRequisitionLine
                {
                    RequisitionId = requisition.Id,
                    ProductSkuId = lineDto.ProductSkuId,
                    UomId = lineDto.UomId,
                    Quantity = lineDto.Quantity,
                    RequisitionBy = dto.RequestedBy ?? userId,
                    StockLotId = lineDto.StockLotId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userId
                };

                _context.MaterialRequisitionLines.Add(line);

                // หัก Stock จาก StockLot พร้อม UOM Conversion
                if (!string.IsNullOrEmpty(lineDto.StockLotId))
                {
                    var stockLot = await _context.StockLots
                        .FirstOrDefaultAsync(s => s.Id == lineDto.StockLotId);

                    if (stockLot == null)
                    {
                        throw new Exception($"StockLot {lineDto.StockLotId} not found");
                    }

                    // คำนวณจำนวนที่ต้องหักจาก StockLot (อาจต้องแปลงหน่วย)
                    decimal quantityToDeduct = lineDto.Quantity;
                    string deductionNote = $"Material requisition for production order {dto.ProductionOrderId}";

                    // ตรวจสอบว่าต้องแปลงหน่วยหรือไม่
                    if (stockLot.UomId != lineDto.UomId)
                    {
                        // ต้องแปลงหน่วยจาก BOM UOM ไป StockLot UOM
                        var convertedQuantity = await _uomConversionService.ConvertQuantityAsync(
                            lineDto.ProductSkuId, 
                            lineDto.UomId, 
                            stockLot.UomId, 
                            lineDto.Quantity);

                        if (!convertedQuantity.HasValue)
                        {
                            throw new Exception($"Cannot convert UOM from {lineDto.UomId} to {stockLot.UomId} for Product SKU {lineDto.ProductSkuId}");
                        }

                        quantityToDeduct = convertedQuantity.Value;
                        deductionNote += $" (Converted from {lineDto.Quantity} {lineDto.UomId} to {quantityToDeduct} {stockLot.UomId})";
                    }

                    // ตรวจสอบว่ามีสต๊อกเพียงพอหรือไม่
                    if (stockLot.Quantity < quantityToDeduct)
                    {
                        throw new Exception($"Insufficient stock in lot {lineDto.StockLotId}. Available: {stockLot.Quantity} {stockLot.UomId}, Required: {quantityToDeduct} {stockLot.UomId} (Original: {lineDto.Quantity} {lineDto.UomId})");
                    }

                    // หักสต๊อก
                    stockLot.Quantity -= quantityToDeduct;
                    stockLot.UpdatedAt = DateTime.UtcNow;
                    stockLot.UpdatedBy = userId;

                    // อัพเดท status ถ้าหมด
                    if (stockLot.Quantity <= 0)
                    {
                        stockLot.Status = "DEPLETED";
                    }

                    // บันทึก StockMove สำหรับการเบิกวัตถุดิบ (MoveTypeId = "1")
                    var stockMove = new Models.StockMove
                    {
                        MoveTypeId = "1", // เบิกวัตถุดิบเพื่อผลิต
                        ProductSkuId = lineDto.ProductSkuId,
                        StockLotId = lineDto.StockLotId,
                        FromWarehouseId = stockLot.WarehouseId, // คลังต้นทาง
                        ToWarehouseId = null, // ไม่มีคลังปลายทาง (เบิกไปใช้)
                        Quantity = quantityToDeduct, // ใช้จำนวนที่แปลงแล้ว
                        UnitCost = stockLot.UnitCost,
                        UomId = stockLot.UomId, // ใช้ UOM ของ StockLot
                        MoveDate = dto.RequisitionDate,
                        ReferenceType = "MATERIAL_REQUISITION",
                        ReferenceId = requisition.Id,
                        Notes = deductionNote,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = userId,
                        UpdatedAt = DateTime.UtcNow,
                        UpdatedBy = userId
                    };

                    _context.StockMoves.Add(stockMove);
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // ดึงข้อมูลที่สร้างเสร็จแล้ว
            return await GetByIdAsync(requisition.Id) 
                ?? throw new Exception("Failed to retrieve created requisition");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<MaterialRequisitionDto> UpdateStatusAsync(string id, string status, string? userId)
    {
        var requisition = await _context.MaterialRequisitions
            .FirstOrDefaultAsync(x => x.Id == id);

        if (requisition == null)
        {
            throw new Exception($"Material Requisition {id} not found");
        }

        requisition.Status = status;
        requisition.UpdatedAt = DateTime.UtcNow;
        requisition.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        return await GetByIdAsync(id) 
            ?? throw new Exception("Failed to retrieve updated requisition");
    }

    /// <summary>
    /// Find the best StockLot for a material requisition line with UOM conversion support
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="requiredUomId">Required UOM from BOM</param>
    /// <param name="requiredQuantity">Required quantity</param>
    /// <param name="warehouseId">Preferred warehouse (optional)</param>
    /// <returns>Best matching StockLot with conversion info</returns>
    public async Task<StockLotRecommendation?> FindBestStockLotAsync(
        string productSkuId, 
        string requiredUomId, 
        decimal requiredQuantity, 
        string? warehouseId = null,
        bool includeReject = false)
    {
        // ใช้ UomConversionService เพื่อหา StockLots ที่เข้ากันได้
        var compatibleStockLots = await _uomConversionService.FindCompatibleStockLotsAsync(
            productSkuId, 
            requiredUomId, 
            requiredQuantity, 
            warehouseId,
            includeReject);

        if (!compatibleStockLots.Any())
            return null;

        // เลือก StockLot ที่ดีที่สุด (เรียงลำดับแล้วจาก UomConversionService)
        var bestMatch = compatibleStockLots.First();

        return new StockLotRecommendation
        {
            StockLotId = bestMatch.StockLot.Id,
            ProductSkuId = productSkuId,
            RequiredUomId = requiredUomId,
            RequiredQuantity = requiredQuantity,
            StockLotUomId = bestMatch.StockLot.UomId,
            AvailableQuantity = bestMatch.StockLot.Quantity,
            ConvertedQuantity = bestMatch.ConvertedQuantity,
            IsExactUomMatch = bestMatch.IsExactMatch,
            CanSupplyRequired = bestMatch.CanSupply,
            ConversionRatio = bestMatch.ConversionRatio,
            WarehouseId = bestMatch.StockLot.WarehouseId
        };
    }

    /// <summary>
    /// Auto-suggest StockLots for Material Requisition creation
    /// </summary>
    /// <param name="bomId">BOM ID to get material requirements</param>
    /// <param name="productionQuantity">Production quantity</param>
    /// <param name="warehouseId">Preferred warehouse</param>
    /// <returns>List of recommended StockLots for each BOM line</returns>
    public async Task<List<MaterialRequisitionSuggestion>> SuggestMaterialRequisitionAsync(
        string bomId, 
        decimal productionQuantity, 
        string? warehouseId = null)
    {
        // ดึงข้อมูล BOM
        var bom = await _context.Boms
            .Include(b => b.BomLines)
            .ThenInclude(bl => bl.ProductSku)
            .FirstOrDefaultAsync(b => b.Id == bomId);

        if (bom == null)
            throw new Exception($"BOM {bomId} not found");

        var suggestions = new List<MaterialRequisitionSuggestion>();

        foreach (var bomLine in bom.BomLines)
        {
            // คำนวณจำนวนที่ต้องการ (รวม scrap factor)
            var requiredQuantity = bomLine.Quantity * productionQuantity;
            if (bomLine.ScrapFactor.HasValue)
            {
                requiredQuantity *= (1 + bomLine.ScrapFactor.Value / 100);
            }

            // หา StockLot ที่เหมาะสม
            // หา StockLot ที่เหมาะสม (Try Normal First)
            var recommendation = await FindBestStockLotAsync(
                bomLine.MaterialId, 
                bomLine.UomId, 
                requiredQuantity, 
                warehouseId,
                false);

            // ✅ Auto-Fallback: Try Reject Stock if Normal Stock is insufficient
            if (recommendation == null || !recommendation.CanSupplyRequired)
            {
                var rejectRec = await FindBestStockLotAsync(
                    bomLine.MaterialId,
                    bomLine.UomId,
                    requiredQuantity,
                    warehouseId,
                    true);
                
                // Use reject recommendation if it's better (i.e., can supply or finding something vs nothing)
                if (rejectRec != null)
                {
                    if (recommendation == null) 
                    {
                        recommendation = rejectRec;
                    }
                    else if (rejectRec.CanSupplyRequired && !recommendation.CanSupplyRequired)
                    {
                        recommendation = rejectRec;
                    }
                    // Else: keep original suggestion (maybe partial good stock is better than partial reject stock?)
                    // Current logic prefers Good Stock Partial over Reject Stock Partial.
                }
            }

            var suggestion = new MaterialRequisitionSuggestion
            {
                BomLineId = bomLine.Id,
                MaterialId = bomLine.MaterialId,
                MaterialName = bomLine.ProductSku.Name,
                RequiredUomId = bomLine.UomId,
                RequiredQuantity = requiredQuantity,
                BaseQuantity = bomLine.Quantity,
                ScrapFactor = bomLine.ScrapFactor,
                Recommendation = recommendation,
                HasSufficientStock = recommendation?.CanSupplyRequired ?? false
            };

            suggestions.Add(suggestion);
        }

        return suggestions;
    }
}
