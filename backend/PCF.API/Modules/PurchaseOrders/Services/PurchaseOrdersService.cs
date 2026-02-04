using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.PurchaseOrders.Dtos;
using PCF.API.Models;
using PCF.API.Modules.SalesOrder.Dtos;
using PCF.API.Utils;
using PCF.API.Modules.StockLot.Services;
using ClosedXML.Excel;
using System.IO.Compression;
using PCF.API.Modules.PurchaseOrders.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PCF.API.Modules.PurchaseOrders.Services;

public class PurchaseOrdersService : IPurchaseOrdersService
{
    private readonly PCFDbContext _db;
    private readonly IUomConversionService _uomConversionService;
    private readonly IStockLotService _stockLotService;

    public PurchaseOrdersService(
        PCFDbContext db,
        IUomConversionService uomConversionService,
        IStockLotService stockLotService)
    {
        _db = db;
        _uomConversionService = uomConversionService;
        _stockLotService = stockLotService;
    }



    public async Task<PurchaseOrderByDateResponseDto> GetByDateAsync(DateOnly date)
    {
        // ใช้ range filter กันปัญหา date_trunc / timezone
        var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);

        // 1) หา PO ก่อน
        var poRows = await (
            from po in _db.PurchaseOrders.AsNoTracking()
            join pol in _db.PurchaseOrderLines.AsNoTracking()
                on po.Id equals pol.PurchaseOrderId
            join sku in _db.ProductSkus.AsNoTracking()
                on pol.ProductSkuId equals sku.Id
            join uom in _db.UOMs.AsNoTracking()
                on pol.UomId equals uom.Id into uomLeft
            from uom in uomLeft.DefaultIfEmpty()
            where po.OrderDate >= startUtc && po.OrderDate < endUtc
            select new
            {
                PurchaseOrderId = po.Id,
                po.OrderDate,

                PurchaseOrderLineId = pol.Id,
                ProductSkuId = sku.Id,
                ProductSkuCode = sku.SkuCode,
                ProductName = sku.Name,
                pol.Quantity,
                pol.UomId,
                UomCode = uom != null ? uom.Code : null,
                UomName = uom != null ? uom.Name : null
            }
        ).ToListAsync();

        if (poRows.Count > 0)
        {
            // ดึง unit conversions ของ SKU ทั้งหมดที่เกี่ยวข้อง
            var skuIds = poRows.Select(x => x.ProductSkuId).Distinct().ToList();

            var skuUoms = await (
                from psu in _db.ProductSkuUoms.AsNoTracking()
                join u in _db.UOMs.AsNoTracking() on psu.UomId equals u.Id
                where skuIds.Contains(psu.ProductSkuId)
                select new ProductSkuUomDto
                {
                    Id = psu.Id,
                    ProductSkuId = psu.ProductSkuId,
                    UomId = psu.UomId,
                    UomCode = u.Code,
                    UomName = u.Name,
                    RatioToBase = psu.RatioToBase,
                    EffectiveFrom = psu.EffectiveFrom,
                    EffectiveTo = psu.EffectiveTo,
                    IsBaseUom = psu.IsBaseUom
                }
            ).ToListAsync();

            var skuUomMap = skuUoms
                .GroupBy(x => x.ProductSkuId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var grouped = poRows
                .GroupBy(x => x.PurchaseOrderId)
                .Select(g => new PurchaseOrderHeaderDto
                {
                    PurchaseOrderId = g.Key,
                    PurchaseOrderNo = g.Key, // ถ้ามีฟิลด์เลขที่ PO จริง ให้เปลี่ยนมาใช้ฟิลด์นั้น
                    OrderDate = g.First().OrderDate,
                    Lines = g.Select(x => new PurchaseOrderLineDto
                    {
                        PurchaseOrderLineId = x.PurchaseOrderLineId,
                        ProductSkuId = x.ProductSkuId,
                        ProductSkuCode = x.ProductSkuCode,
                        ProductName = x.ProductName,
                        Quantity = x.Quantity,
                        UomId = x.UomId,
                        UomCode = x.UomCode,
                        UomName = x.UomName,
                        AvailableUoms = skuUomMap.TryGetValue(x.ProductSkuId, out var list)
                            ? list
                            : new List<ProductSkuUomDto>()
                    }).ToList()
                })
                .ToList();

            return new PurchaseOrderByDateResponseDto
            {
                Source = "purchase_orders",
                Date = startUtc,
                PurchaseOrders = grouped
            };
        }

        // 2) ถ้าไม่เจอ PO -> ไปหา Sales Orders
        var soAgg = await (
            from so in _db.SalesOrders.AsNoTracking()
            join sol in _db.SalesOrderLines.AsNoTracking()
                on so.Id equals sol.OrderId
            join sku in _db.ProductSkus.AsNoTracking()
                on sol.ProductSkuId equals sku.Id
            join uom in _db.UOMs.AsNoTracking()
                on sol.UomId equals uom.Id into uomLeft
            from uom in uomLeft.DefaultIfEmpty()
            where so.OrderDate >= startUtc && so.OrderDate < endUtc
            group new { sol, sku, uom } by new
            {
                skuId = sku.Id,
                skuCode = sku.SkuCode,
                skuName = sku.Name,
                uomId = sol.UomId,
                uomCode = uom != null ? uom.Code : null,
                uomName = uom != null ? uom.Name : null
            }
            into g
            select new PurchaseOrderLineDto
            {
                PurchaseOrderLineId = null,
                ProductSkuId = g.Key.skuId,
                ProductSkuCode = g.Key.skuCode,
                ProductName = g.Key.skuName,
                Quantity = g.Sum(x => x.sol.Quantity),
                UomId = g.Key.uomId,
                UomCode = g.Key.uomCode,
                UomName = g.Key.uomName,
                AvailableUoms = new List<ProductSkuUomDto>() // เติมทีหลัง
            }
        ).ToListAsync();

        if (soAgg.Count > 0)
        {
            var skuIds = soAgg.Select(x => x.ProductSkuId).Distinct().ToList();

            var skuUoms = await (
                from psu in _db.ProductSkuUoms.AsNoTracking()
                join u in _db.UOMs.AsNoTracking() on psu.UomId equals u.Id
                where skuIds.Contains(psu.ProductSkuId)
                select new ProductSkuUomDto
                {
                    Id = psu.Id,
                    ProductSkuId = psu.ProductSkuId,
                    UomId = psu.UomId,
                    UomCode = u.Code,
                    UomName = u.Name,
                    RatioToBase = psu.RatioToBase,
                    EffectiveFrom = psu.EffectiveFrom,
                    EffectiveTo = psu.EffectiveTo,
                    IsBaseUom = psu.IsBaseUom
                }
            ).ToListAsync();

            var skuUomMap = skuUoms
                .GroupBy(x => x.ProductSkuId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var line in soAgg)
            {
                line.AvailableUoms = skuUomMap.TryGetValue(line.ProductSkuId, out var list)
                    ? list
                    : new List<ProductSkuUomDto>();
            }

            // Sales fallback: ส่งเป็น “1 header” เพื่อให้ frontend แสดงแบบมีหัวข้อได้เหมือนกัน
            var header = new PurchaseOrderHeaderDto
            {
                PurchaseOrderId = null,
                PurchaseOrderNo = null,
                OrderDate = startUtc,
                Lines = soAgg
            };

            return new PurchaseOrderByDateResponseDto
            {
                Source = "sales_orders",
                Date = startUtc,
                PurchaseOrders = new List<PurchaseOrderHeaderDto> { header }
            };
        }

        // 3) ไม่เจออะไรเลย
        return new PurchaseOrderByDateResponseDto
        {
            Source = "none",
            Date = startUtc,
            PurchaseOrders = new List<PurchaseOrderHeaderDto>()
        };
    }

    /// <summary>
    /// ✅ BOM-BASED WORKFLOW: Confirm Sales Orders และสร้าง Purchase Orders จากวัตถุดิบใน BOM
    /// 
    /// ขั้นตอน:
    /// 1. Confirm Sales Orders (เปลี่ยนสถานะเป็น CONFIRMED)
    /// 2. ดึง Product SKU IDs จาก Sales Order Lines
    /// 3. ดึง BOMs (Bill of Materials) สำหรับ Product SKUs เหล่านั้น
    /// 4. คำนวณ Material Requirements จาก BOM Lines (MaterialId, Quantity, UomId)
    /// 5. หา Suppliers ที่ขายวัตถุดิบ (MaterialId) เหล่านั้น
    /// 6. สร้าง Purchase Orders แยกตาม Supplier และวัน
    /// 
    /// ⚠️ สำคัญ: ใช้ MaterialId จาก BOM (วัตถุดิบ) ไม่ใช่ ProductSkuId (สินค้าสำเร็จรูป)
    /// ตัวอย่าง: ลูกค้าสั่ง "ขนมปัง" → BOM แสดง "แป้ง, นม, เนย" → หา Supplier ที่ขาย "แป้ง, นม, เนย"
    /// </summary>
    public async Task<ConfirmSalesToPurchaseResponseDto> ConfirmSalesToPurchaseAsync(
        ConfirmSalesToPurchaseRequestDto request,
        string? currentUserId)
    {
        if (request.SalesOrderIds == null || request.SalesOrderIds.Count == 0)
        {
            return new ConfirmSalesToPurchaseResponseDto
            {
                Result = "none",
                Message = "กรุณาส่ง SalesOrderIds อย่างน้อย 1 รายการ"
            };
        }

        var nowUtc = DateTime.UtcNow;

        // 1) โหลด SalesOrders ตาม id + lines
        var salesOrders = await _db.SalesOrders
            .Include(o => o.SalesOrderLines)
            .Where(o => request.SalesOrderIds.Contains(o.Id))
            .ToListAsync();

        if (salesOrders.Count == 0)
        {
            return new ConfirmSalesToPurchaseResponseDto
            {
                Result = "none",
                SalesOrdersFound = 0,
                Message = "ไม่พบ sales_orders ตาม id ที่ส่งมา"
            };
        }

        // 2) ถ้า “ตั้งแต่แรก” ทั้งหมด CONFIRMED -> ไม่ทำอะไรเลย
        if (salesOrders.All(o => o.Status == "CONFIRMED"))
        {
            return new ConfirmSalesToPurchaseResponseDto
            {
                Result = "already_confirmed",
                SalesOrdersFound = salesOrders.Count,
                SalesOrdersConfirmed = 0,
                Message = "sales_orders ที่เลือกเป็น CONFIRMED อยู่แล้วทั้งหมด จึงไม่ทำรายการใด ๆ"
            };
        }

        await using var tx = await _db.Database.BeginTransactionAsync();

        // 3) Confirm เฉพาะที่ยังไม่ CONFIRMED
        var toConfirm = salesOrders.Where(o => o.Status != "CONFIRMED").ToList();

        // ✅ RE-ENABLE VALIDATION LOGIC (Validation Only, Deferred PO Creation)
        var allLines = toConfirm.SelectMany(so => so.SalesOrderLines).ToList();
        var skuIds = allLines.Select(l => l.ProductSkuId).Distinct().ToList();

        // 5.1) ดึง BOMs สำหรับ Product SKUs ที่ลูกค้าสั่ง (สถานะ ACTIVE)
        var boms = await _db.Boms
            .Include(b => b.BomLines)
            .Where(b =>
                skuIds.Contains(b.ProductSkuId) &&
                b.Status == "ACTIVE" &&
                (b.EffectiveDate == null || b.EffectiveDate <= nowUtc) &&
                (b.ExpiryDate == null || b.ExpiryDate >= nowUtc))
            .ToListAsync();

        // 5.2) สร้าง Dictionary: ProductSkuId → List<BomLine>
        var bomLinesByProductSku = boms
            .ToDictionary(
                b => b.ProductSkuId,
                b => b.BomLines.ToList()
            );

        // ตรวจสอบว่ามี BOM สำหรับทุก Product SKU หรือไม่
        var missingBoms = skuIds.Where(id => !bomLinesByProductSku.ContainsKey(id)).ToList();
        if (missingBoms.Count > 0)
        {
            var productSkuCodes = await _db.ProductSkus
                .Where(ps => missingBoms.Contains(ps.Id))
                .Select(ps => ps.SkuCode)
                .ToListAsync();

            throw new InvalidOperationException(
                $"ไม่พบ BOM สำหรับสินค้า: {string.Join(", ", productSkuCodes)} " +
                $"(Product SKU IDs: {string.Join(", ", missingBoms)}). " +
                $"กรุณาสร้าง BOM สำหรับสินค้าเหล่านี้ก่อนทำการ Confirm");
        }

        // 5.3) รวบรวม Material IDs (วัตถุดิบ) จากทุก BOM Lines
        var allMaterialIds = bomLinesByProductSku.Values
            .SelectMany(lines => lines.Select(line => line.MaterialId))
            .Distinct()
            .ToList();

        // 5.4) ✅ หา Suppliers ที่ขายวัตถุดิบเหล่านี้
        var materialSkuCodes = await _db.ProductSkus
            .Where(ps => allMaterialIds.Contains(ps.Id))
            .Select(ps => new { ps.Id, ps.SkuCode })
            .ToListAsync();

        var skuCodeToIdMap = materialSkuCodes.ToDictionary(x => x.SkuCode, x => x.Id);
        var allSkuCodes = materialSkuCodes.Select(x => x.SkuCode).ToList();

        var supplierProductsRaw = await _db.SupplierProducts
            .Where(sp =>
                (allMaterialIds.Contains(sp.ProductSkuId) || allSkuCodes.Contains(sp.ProductSkuId)) &&
                (sp.Active == null || sp.Active == true) &&
                sp.EffectiveFrom <= nowUtc &&
                (sp.EffectiveTo == null || sp.EffectiveTo >= nowUtc) &&
                sp.DeletedAt == null)
            .ToListAsync();

        var supplierProducts = supplierProductsRaw
            .Select(sp =>
            {
                var isSkuCode = allSkuCodes.Contains(sp.ProductSkuId);
                if (isSkuCode && skuCodeToIdMap.TryGetValue(sp.ProductSkuId, out var actualId))
                {
                    return new SupplierProduct
                    {
                        Id = sp.Id,
                        SupplierId = sp.SupplierId,
                        ProductSkuId = actualId,
                        SupplierProductCode = sp.SupplierProductCode,
                        SupplierProductName = sp.SupplierProductName,
                        UomId = sp.UomId,
                        UnitPrice = sp.UnitPrice,
                        Currency = sp.Currency,
                        MinOrderQty = sp.MinOrderQty,
                        LeadTimeDays = sp.LeadTimeDays,
                        IsPreferred = sp.IsPreferred,
                        Active = sp.Active,
                        EffectiveFrom = sp.EffectiveFrom,
                        EffectiveTo = sp.EffectiveTo,
                        Notes = sp.Notes,
                        CreatedAt = sp.CreatedAt,
                        UpdatedAt = sp.UpdatedAt,
                        DeletedAt = sp.DeletedAt,
                        CreatedBy = sp.CreatedBy,
                        UpdatedBy = sp.UpdatedBy
                    };
                }
                return sp;
            })
            .ToList();

        // 5.5) Dictionary: MaterialId → SupplierProduct (Preferred or First Created)
        var supplierByMaterial = supplierProducts
            .GroupBy(sp => sp.ProductSkuId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.IsPreferred == true)
                      .ThenBy(x => x.CreatedAt)
                      .First()
            );

        // ✅ FIX: Only check for missing suppliers on PURCHASABLE materials
        // Get IsPurchasable flag for all materials
        var purchasableMaterialIds = await _db.ProductSkus
            .Where(ps => allMaterialIds.Contains(ps.Id) && ps.IsPurchasable == true)
            .Select(ps => ps.Id)
            .ToListAsync();

        var missingSuppliers = purchasableMaterialIds.Where(id => !supplierByMaterial.ContainsKey(id)).ToList();
        if (missingSuppliers.Count > 0)
        {
            // ✅ คำนวณ Required Quantity สำหรับวัตถุดิบที่ไม่มี supplier
            var missingMaterialsWithQty = new List<(string MaterialId, string UomId, decimal TotalQuantity)>();
            var groupsByDayForMissing = toConfirm.GroupBy(so => so.OrderDate.Date).ToList();

            foreach (var dayGroup in groupsByDayForMissing)
            {
                var dayLines = dayGroup.SelectMany(o => o.SalesOrderLines).ToList();

                foreach (var line in dayLines)
                {
                    if (!bomLinesByProductSku.TryGetValue(line.ProductSkuId, out var bomLines))
                        continue;

                    var baseQuantity = await ConvertLineQuantityToBaseAsync(line.ProductSkuId, line.UomId, line.Quantity);

                    foreach (var bomLine in bomLines)
                    {
                        if (!missingSuppliers.Contains(bomLine.MaterialId)) continue;

                        decimal requiredQty = bomLine.Quantity * baseQuantity;
                        if (bomLine.ScrapFactor.HasValue)
                            requiredQty *= (1 + bomLine.ScrapFactor.Value / 100m);

                        var mat = await _db.ProductSkus.AsNoTracking().FirstOrDefaultAsync(p => p.Id == bomLine.MaterialId);
                        if (mat?.ProductType == "PACKAGING_MATERIAL")
                            requiredQty = Math.Ceiling(requiredQty);

                        missingMaterialsWithQty.Add((MaterialId: bomLine.MaterialId, UomId: bomLine.UomId, TotalQuantity: requiredQty));
                    }
                }
            }

            var aggregatedMissing = missingMaterialsWithQty
                .GroupBy(m => new { m.MaterialId, m.UomId })
                .Select(g => new { g.Key.MaterialId, g.Key.UomId, TotalQuantity = g.Sum(x => x.TotalQuantity) })
                .ToList();

            var materialNames = await _db.ProductSkus
                .Include(ps => ps.Product)
                .Where(ps => missingSuppliers.Contains(ps.Id))
                .Select(ps => new
                {
                    ps.Id,
                    ps.SkuCode,
                    ProductName = ps.Product.Name,
                    SkuName = ps.Name
                })
                .ToListAsync();

            var missingSuppliersList = materialNames
                .Select(m =>
                {
                    var nameTh = !string.IsNullOrWhiteSpace(m.SkuName?.Th) ? m.SkuName.Th : m.ProductName?.Th ?? m.ProductName?.En ?? "";
                    var nameEn = !string.IsNullOrWhiteSpace(m.SkuName?.En) ? m.SkuName.En : m.ProductName?.En ?? m.ProductName?.Th ?? "";
                    var materialQty = aggregatedMissing.FirstOrDefault(x => x.MaterialId == m.Id);

                    return new MissingSupplierMaterialDto
                    {
                        MaterialId = m.Id,
                        SkuCode = m.SkuCode,
                        NameTh = nameTh,
                        NameEn = nameEn,
                        RequiredQuantity = materialQty?.TotalQuantity ?? 0,
                        UomId = materialQty?.UomId ?? ""
                    };
                })
                .ToList();

            return new ConfirmSalesToPurchaseResponseDto
            {
                Result = "missing_suppliers",
                SalesOrdersFound = salesOrders.Count,
                SalesOrdersConfirmed = toConfirm.Count,
                PurchaseOrdersAlreadyExist = false,
                PurchaseOrdersCreated = 0,
                PurchaseOrderLinesCreated = 0,
                PurchaseOrderIds = new List<string>(),
                MissingSuppliers = missingSuppliersList,
                Message = $"พบ {missingSuppliersList.Count} วัตถุดิบที่ยังไม่มี Supplier กรุณาเลือก Supplier"
            };
        }

        // 6) ✅ Update Sales Order Status (แต่ไม่สร้าง PO)
        var createPurchaseOrders = false; // ✅ Force logic flow: only confirm sales, deferred PO

        foreach (var so in toConfirm)
        {
            so.Status = "CONFIRMED";
            so.UpdatedAt = nowUtc;
            //so.UpdatedBy = currentUserId;
        }
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        // ✅ NEW: 7) Check Stock Sufficiency for Finished Goods
        var stockCheckResults = new List<FinishedGoodStockCheckDto>();
        var allSufficient = true;

        foreach (var line in allLines)
        {
            // 1) Get Physical Stock (AVAILABLE status only)
            var totalStock  = await _db.StockLots
                .Where(lot => lot.ProductSkuId == line.ProductSkuId 
                           && lot.Status == "AVAILABLE" 
                           && lot.IsReject != true
                           && lot.Quantity > 0)
                .SumAsync(lot => lot.Quantity);

            // 2) Get Pending Deliveries (Committed)
            var pendingDeliveries = await _db.DeliveryOrderLines
                .Where(dol => dol.ProductSkuId == line.ProductSkuId)
                .Include(dol => dol.DeliveryOrder)
                .Where(dol => dol.DeliveryOrder.Status != "DELIVERED")
                .SumAsync(dol => dol.OrderedQuantity);

            // 3) Get Reserved Stock (Confirmed SOs from OTHER batches)
            // IMPORTANT: Exclude current batch of SOs to avoid double counting
            var currentSoIds = toConfirm.Select(s => s.Id).ToList();
            var reservedForOtherSOs = await (
                from sol in _db.SalesOrderLines
                join so in _db.SalesOrders on sol.OrderId equals so.Id
                where sol.ProductSkuId == line.ProductSkuId
                    && so.Status == "CONFIRMED"
                    && !currentSoIds.Contains(so.Id) 
                select sol.Quantity
            ).SumAsync();

            // 4) Calculate True Available Stock
            var availableStock = Math.Max(0, totalStock - pendingDeliveries - reservedForOtherSOs);

            // 5) Get Reject Stock
            var rejectStock = await _db.StockLots
                .Where(lot => lot.ProductSkuId == line.ProductSkuId 
                           && lot.IsReject == true
                           && lot.Quantity > 0)
                .SumAsync(lot => lot.Quantity);

            // 6) Get Incoming Stock (Confirmed POs - Received)
            // Note: Simplistic check for PoLines not fully received? 
            // Better: Sum(PoLine.Quantity - Received) for Confirmed/Printed POs
            var incomingStock = await _db.PurchaseOrderLines
                .AsNoTracking()
                .Include(pol => pol.PurchaseOrder)
                .Where(pol => pol.ProductSkuId == line.ProductSkuId
                              && (pol.PurchaseOrder.Status == "CONFIRMED" || pol.PurchaseOrder.Status == "PRINTED"))
                .Select(pol => new
                {
                    pol.Quantity,
                    ReceivedQty = _db.GoodsReceiptLines
                        .Where(grl => grl.PoLineId == pol.Id && grl.QualityStatus != "REJECTED")
                        .Sum(grl => (decimal?)grl.ReceivedQuantity) ?? 0m
                })
                .SumAsync(x => (decimal?)(x.Quantity - x.ReceivedQty)) ?? 0m;
            // Get product info
            var sku = await _db.ProductSkus
                .Include(ps => ps.Product)
                .AsNoTracking()
                .FirstOrDefaultAsync(ps => ps.Id == line.ProductSkuId);

            var requiredQty = line.Quantity;
            
            // ✅ Check flag per SKU (Frontend sends SKU Codes)
            var useRejectForThisSku = request.IncludeRejectForSkus != null && 
                                      request.IncludeRejectForSkus.Contains(sku?.SkuCode ?? "");

            var effectiveRejectStock = useRejectForThisSku ? rejectStock : 0;
            var totalAvailablePhysical = availableStock + effectiveRejectStock;
            
            // Shortage ignores Incoming (Physical Shortage)
            var shortage = Math.Max(0, requiredQty - totalAvailablePhysical);
            var isSufficient = totalAvailablePhysical >= requiredQty;

            if (!isSufficient) allSufficient = false;

            stockCheckResults.Add(new FinishedGoodStockCheckDto
            {
                ProductSkuId = line.ProductSkuId,
                ProductSkuCode = sku?.SkuCode,
                ProductName = sku?.Name?.Th ?? sku?.Name?.En ?? sku?.Product?.Name?.Th ?? sku?.Product?.Name?.En,
                RequiredQty = requiredQty,
                AvailableStock = availableStock,
                RejectStock = rejectStock, // Still report actual reject stock exist
                Shortage = shortage,
                IncomingStock = incomingStock, // ✅ NEW field
                IsSufficient = isSufficient
            });
        }

        // Aggregate by ProductSkuId (in case same product in multiple lines)
        var aggregatedStockCheck = stockCheckResults
            .GroupBy(x => x.ProductSkuId)
            .Select(g => {
                var first = g.First();
                var useReject = request.IncludeRejectForSkus != null && 
                               request.IncludeRejectForSkus.Contains(first.ProductSkuCode ?? "");
                var effectiveReject = useReject ? first.RejectStock : 0;
                var totalRequired = g.Sum(x => x.RequiredQty);

                return new FinishedGoodStockCheckDto
                {
                    ProductSkuId = g.Key,
                    ProductSkuCode = first.ProductSkuCode,
                    ProductName = first.ProductName,
                    RequiredQty = totalRequired,
                    AvailableStock = first.AvailableStock, 
                    RejectStock = first.RejectStock,
                    IncomingStock = first.IncomingStock, 
                    Shortage = Math.Max(0, totalRequired - first.AvailableStock - effectiveReject),
                    IsSufficient = (first.AvailableStock + effectiveReject) >= totalRequired
                };
            })
            .ToList();

        allSufficient = aggregatedStockCheck.All(x => x.IsSufficient);

        return new ConfirmSalesToPurchaseResponseDto
        {
            Result = allSufficient ? "stock_sufficient" : "confirmed_sales_only",
            SalesOrdersFound = salesOrders.Count,
            SalesOrdersConfirmed = toConfirm.Count,
            PurchaseOrdersAlreadyExist = false,
            PurchaseOrdersCreated = 0,
            PurchaseOrderLinesCreated = 0,
            PurchaseOrderIds = new List<string>(),
            IsStockSufficient = allSufficient,
            FinishedGoodsStockCheck = aggregatedStockCheck,
            Message = allSufficient 
                ? $"Confirm สำเร็จ! Stock พอสำหรับทุกสินค้า - สามารถไปหน้าส่งของได้เลย"
                : $"Confirm SalesOrders สำเร็จ ({toConfirm.Count} รายการ) - บางสินค้ายังมี Stock ไม่พอ"
        };
    }

    /// <summary>
    /// แปลงจำนวนจาก Sales Order Line UOM เป็น Base UOM
    /// ถ้าแปลงไม่ได้จะใช้จำนวนเดิม (fallback)
    /// </summary>
    private async Task<decimal> ConvertLineQuantityToBaseAsync(string productSkuId, string uomId, decimal quantity)
    {
        var baseQuantity = await _uomConversionService.ConvertToBaseAsync(productSkuId, uomId, quantity);
        return baseQuantity ?? quantity; // ถ้าแปลงไม่ได้ใช้ค่าเดิม
    }

    /// <summary>
    /// ✅ Helper: Extract SalesOrderIds from PurchaseOrder.Notes
    /// Notes format: "Created from SalesOrderIds: SO-123,SO-456"
    /// </summary>
    private static IEnumerable<string> ExtractSalesOrderIds(string notes)
    {
        if (string.IsNullOrEmpty(notes)) return Enumerable.Empty<string>();

        var match = System.Text.RegularExpressions.Regex.Match(notes, @"SalesOrderIds?:\s*(.+)$");
        if (!match.Success) return Enumerable.Empty<string>();

        return match.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => id.Trim());
    }

    /// <summary>
    /// ✅ ดึง Purchase Order Suggestions พร้อมคำนวณ stock และแนะนำจำนวนที่ควรสั่ง
    /// ✅ แก้ไข: คำนวณวัตถุดิบจาก "จำนวนสินค้าที่ส่งได้จริง" (หัก pending deliveries ของสินค้าสำเร็จรูป)
    /// </summary>
    public async Task<PurchaseOrderSuggestionsResponseDto> GetPurchaseOrderSuggestionsAsync(DateOnly date, string[]? includeRejectForSkus = null)
    {
        var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);


        // ✅ FIX: Thai day starts 7 hours BEFORE UTC day
        var thaiOffsetUtc = startUtc.AddHours(-7);

        Console.WriteLine($"[DEBUG-FLOW] === GetPurchaseOrderSuggestionsAsync Started ===");
        Console.WriteLine($"[DEBUG-FLOW] Date: {date}, Thai Offset: {thaiOffsetUtc}, End: {endUtc}");
        
        // ✅ Get ALL confirmed SalesOrders for CALCULATION (TotalDemand)
        var salesOrders = await _db.SalesOrders
            .Include(so => so.SalesOrderLines)
            .Where(so => so.OrderDate >= thaiOffsetUtc && so.OrderDate < endUtc
                                                   && so.Status == "CONFIRMED")
            .ToListAsync();

        Console.WriteLine($"[DEBUG-FLOW] Found {salesOrders.Count} Confirmed SalesOrders for this date");


        var pos = await _db.PurchaseOrders
            .Include(po => po.PurchaseOrderLines)
            .Include(po => po.Supplier)
            // ✅ FIX: Get ALL Draft POs created before end of day (includes timezone shifts & backlog)
            .Where(po => po.OrderDate < endUtc && po.Status == "DRAFT")
            .ToListAsync();

        // ✅ FIX: Removed hasConfirmedPos check - now we filter by Notes to exclude processed SalesOrders
        // This allows new SalesOrders to appear in suggestions even after some POs are confirmed
        
        // ✅ NEW: Don't create virtual suggestions if there are CONFIRMED or PRINTED POs
        // (Those POs already processed the SalesOrders, even if Notes field is empty)
        var hasConfirmedOrPrintedPos = await _db.PurchaseOrders
            .AnyAsync(po => po.OrderDate >= thaiOffsetUtc && po.OrderDate < endUtc && (po.Status == "CONFIRMED" || po.Status == "PRINTED"));

        if (pos.Count == 0 && !hasConfirmedOrPrintedPos)
        {
            // Build virtual suggestions from confirmed SalesOrders
            // ✅ FIX: Pass ALL salesOrders - the PendingPO calculation already deducts confirmed PO quantities
            // This allows remaining materials (from different suppliers) to still appear
            var virtualSuggestions =
                await BuildVirtualSuggestionsFromConfirmedSalesAsync(date, salesOrders, salesOrders, includeRejectForSkus);
            
            // ✅ NEW: Get Finished Goods with Reject Stock
            var virtualFgIds = salesOrders.SelectMany(so => so.SalesOrderLines).Select(l => l.ProductSkuId).Distinct().ToList();
            var virtualFgReject = await GetFinishedGoodsWithRejectStockAsync(virtualFgIds);
            
            return new PurchaseOrderSuggestionsResponseDto 
            { 
                Date = startUtc, 
                Suggestions = virtualSuggestions,
                FinishedGoodsWithRejectStock = virtualFgReject
            };
        }

        // ============================
        // ✅ DEBUG CALC: เก็บ sales lines ที่ป้อนเข้า
        // ============================
        var salesLineInputsByFinished = new Dictionary<string, List<SalesOrderLineInputDto>>();
        var totalDemandByProduct = new Dictionary<string, decimal>();

        foreach (var so in salesOrders)
        {
            Console.WriteLine($"[DEBUG-DEMAND] Processing SO: {so.Id}, OrderDate: {so.OrderDate}, Status: {so.Status}");
            foreach (var line in so.SalesOrderLines)
            {
                if (!totalDemandByProduct.ContainsKey(line.ProductSkuId))
                    totalDemandByProduct[line.ProductSkuId] = 0;

                totalDemandByProduct[line.ProductSkuId] += line.Quantity;
                Console.WriteLine($"[DEBUG-DEMAND]   Line: Product={line.ProductSkuId}, Qty={line.Quantity}, RunningTotal={totalDemandByProduct[line.ProductSkuId]}");

                if (!salesLineInputsByFinished.ContainsKey(line.ProductSkuId))
                    salesLineInputsByFinished[line.ProductSkuId] = new List<SalesOrderLineInputDto>();

                salesLineInputsByFinished[line.ProductSkuId].Add(new SalesOrderLineInputDto
                {
                    SalesOrderId = so.Id,
                    SalesOrderLineId = line.Id,
                    UomId = line.UomId,
                    Quantity = line.Quantity
                });
            }
        }

        Console.WriteLine($"[DEBUG-DEMAND] Total Demand Summary:");
        foreach (var (productSkuId, demand) in totalDemandByProduct)
        {
            Console.WriteLine($"[DEBUG-DEMAND]   Product={productSkuId}, TotalDemand={demand}");
        }

        // ============================
        // ✅ DEBUG CALC: คำนวณ shortage ของ finished goods
        // ============================
        var finishedCalcMap = new Dictionary<string, FinishedGoodCalcDto>();
        var totalShortageByProduct = new Dictionary<string, decimal>();

        foreach (var (productSkuId, totalDemand) in totalDemandByProduct)
        {
            var totalStock = await _db.StockLots
                .Where(lot => lot.ProductSkuId == productSkuId && lot.Status == "AVAILABLE")
                .SumAsync(lot => lot.Quantity);

            if (includeRejectForSkus != null && includeRejectForSkus.Contains(productSkuId))
            {
                var fgRejectQty = await _db.StockLots
                    .Where(lot => lot.ProductSkuId == productSkuId && lot.IsReject == true && lot.Quantity > 0)
                    .SumAsync(lot => lot.Quantity);
                
                if (fgRejectQty > 0)
                {
                    totalStock += fgRejectQty;
                    Console.WriteLine($"[DEBUG-SVC] Included Reject Stock for Finished Good {productSkuId}: {fgRejectQty}");
                }
            }

            var totalPendingDeliveries = await _db.DeliveryOrderLines
                .Where(dol => dol.ProductSkuId == productSkuId)
                .Include(dol => dol.DeliveryOrder)
                .Where(dol => dol.DeliveryOrder.Status != "DELIVERED")
                .SumAsync(dol => dol.OrderedQuantity);

            // ✅ NEW: Calculate Reserved Stock (Confirmed SOs from OTHER batches that haven't been delivered yet)
            // This prevents the same Free Stock from being counted multiple times
            var currentSoIds = salesOrders.Select(s => s.Id).ToList();
            var totalReservedForOtherSOs = await (
                from sol in _db.SalesOrderLines
                join so in _db.SalesOrders on sol.OrderId equals so.Id
                where sol.ProductSkuId == productSkuId
                    && so.Status == "CONFIRMED"
                    && !currentSoIds.Contains(so.Id) // Exclude currently processing SOs
                select sol.Quantity
            ).SumAsync();

            // ✅ UPDATED: Deduct both pending deliveries AND reserved stock
            var availableStock = Math.Max(0, totalStock - totalPendingDeliveries - totalReservedForOtherSOs);
            var shortage = Math.Max(0, totalDemand - availableStock);

            Console.WriteLine($"[DEBUG-STOCK] Product {productSkuId}: Stock={totalStock}, PendingDelivery={totalPendingDeliveries}, Reserved={totalReservedForOtherSOs}, Available={availableStock}, Demand={totalDemand}, Shortage={shortage}");

            finishedCalcMap[productSkuId] = new FinishedGoodCalcDto
            {
                FinishedProductSkuId = productSkuId,
                TotalDemand = totalDemand,
                TotalStock = totalStock,
                TotalPendingDeliveries = totalPendingDeliveries,
                AvailableForDelivery = availableStock,
                Shortage = shortage,
                SalesOrderLines = salesLineInputsByFinished.TryGetValue(productSkuId, out var lst) ? lst : new()
            };

            // if (shortage > 0) // ✅ Allow all active demand even if stocked
                totalShortageByProduct[productSkuId] = shortage;
        }

        // 5) ดึง BOMs ของ finished goods ที่ขาด
        var finishedGoodIds = totalShortageByProduct.Keys.ToList();
        var boms = await _db.Boms
            .Include(b => b.BomLines)
            .Where(b => finishedGoodIds.Contains(b.ProductSkuId) && b.Status == "ACTIVE")
            .ToListAsync();

        var bomByProduct = boms.ToDictionary(b => b.ProductSkuId, b => b);
        // ============================
        // ✅ DEBUG CALC: แตก BOM -> material requirements + contributions
        // ============================
        var materialRequirements = new Dictionary<string, decimal>(); // MaterialId -> RequiredQty (วัตถุดิบที่ต้องสั่ง)
        var materialPackCounts = new Dictionary<string, decimal>(); // MaterialId -> PackCount (จำนวนหน่วยที่ต้องผลิต)
        var materialUoms = new Dictionary<string, string>(); // MaterialId -> UomId
        var materialContribs = new Dictionary<string, List<MaterialContributionDto>>(); // MaterialId -> traces
        
        foreach (var (productSkuId, shortage) in totalShortageByProduct)
        {
            if (!bomByProduct.TryGetValue(productSkuId, out var bom)) continue;

             // sales lines ของ finished good นี้ (เอาไปทำ trace)
            var srcLines = salesLineInputsByFinished.TryGetValue(productSkuId, out var ls)
                ? ls
                : new List<SalesOrderLineInputDto>();
            var primaryLine = srcLines.FirstOrDefault();
            var salesUomId = primaryLine?.UomId;

            // ✅ FIX: Unify PackCount Calculation
            // 1. Calculate PackCount ONCE for the finished product
            // 2. Use that PackCount for ALL BOM lines (Basil, Bag, Sticker, etc.)

            decimal finalPackCount = shortage; // Default: Count-based (Pack)

            if (!string.IsNullOrEmpty(salesUomId))
            {
                var finishedProduct =
                    await _db.ProductSkus.AsNoTracking().FirstOrDefaultAsync(ps => ps.Id == productSkuId);
                if (finishedProduct != null && finishedProduct.UomId != salesUomId) // UOMs are different
                {

                    bool conversionFound = false;

                    // ✅ FIX: Check if finished product UOM is weight-based
                    bool finishedUomIsWeight = IsWeightBasedUom(finishedProduct.UomId);

                    // Attempt 1: Direct Conversion (only if finished UOM is count-based like "pack" or "head")
                    // If finished UOM is weight-based (gram), skip direct conversion
                    if (!finishedUomIsWeight)
                    {
                        var directPack = await _uomConversionService.ConvertQuantityAsync(
                            productSkuId, salesUomId, finishedProduct.UomId, shortage);

                        if (directPack.HasValue)
                        {
                            finalPackCount = directPack.Value;
                            conversionFound = true;
                        }
                    }

                    // Attempt 2: Infer from BOM Materials (if direct conversion fails)
                    // e.g. 10 kg Basil -> 10000g Basil (Material) -> 10000 / 40g (per pack) = 250 Packs
                    if (!conversionFound)
                    {
                        // ✅ FIX: Sort BOM lines to prioritize weight-based materials (gram/kg)
                        var sortedBomLines = bom.BomLines
                            .OrderByDescending(bl => IsWeightBasedUom(bl.UomId))
                            .ToList();

                        foreach (var bomLine in sortedBomLines)
                        {
                            // ✅ FIX: Only use weight-based BOM lines for pack count calculation
                            if (!IsWeightBasedUom(bomLine.UomId))
                                continue;

                            // Try conversion using material's UOM configs first
                            var convertedQty = await _uomConversionService.ConvertQuantityAsync(
                                bomLine.MaterialId, salesUomId, bomLine.UomId, shortage);

                            // ✅ FIX: Fallback to standard weight conversion if service returns null
                            if (!convertedQty.HasValue)
                            {
                                convertedQty = TryStandardWeightConversion(salesUomId, bomLine.UomId, shortage);
                            }

                            if (convertedQty.HasValue && bomLine.Quantity > 0)
                            {
                                finalPackCount = convertedQty.Value / bomLine.Quantity;
                                conversionFound = true;
                                break; // Use the first successful conversion to determine pack count
                            }
                        }
                    }
                }
            }

            foreach (var bomLine in bom.BomLines)
            {
                // ✅ All lines now use the SAME PackCount
                // RequiredQty = 250 Pack * 40g = 10000g
                // RequiredQty = 250 Pack * 1 Bag = 250 Bags
                var linePackCount = finalPackCount;
                var requiredQty = linePackCount * bomLine.Quantity;

                if (bomLine.ScrapFactor.HasValue)
                {
                    requiredQty *= (1 + bomLine.ScrapFactor.Value / 100m);
                }

                // ✅ Round up ONLY for packaging materials
                var mat = await _db.ProductSkus.AsNoTracking().FirstOrDefaultAsync(p => p.Id == bomLine.MaterialId);
                if (mat?.ProductType == "PACKAGING_MATERIAL")
                {
                    requiredQty = Math.Ceiling(requiredQty);
                }

                if (!materialRequirements.ContainsKey(bomLine.MaterialId))
                {
                    materialRequirements[bomLine.MaterialId] = 0;
                    materialPackCounts[bomLine.MaterialId] = 0;
                    materialUoms[bomLine.MaterialId] = bomLine.UomId;
                    materialContribs[bomLine.MaterialId] = new List<MaterialContributionDto>();
                }

                materialRequirements[bomLine.MaterialId] += requiredQty;
                materialPackCounts[bomLine.MaterialId] += linePackCount;

                // ✅ DEBUG CALC: ใส่ trace แบบ "แยกตาม sales order line"
                foreach (var sl in srcLines)
                {
                    materialContribs[bomLine.MaterialId].Add(new MaterialContributionDto
                    {
                        FinishedProductSkuId = productSkuId,
                        SalesOrderId = sl.SalesOrderId,
                        SalesOrderLineId = sl.SalesOrderLineId,
                        SalesLineQty = sl.Quantity,
                        FinishedShortage = linePackCount, // ✅ ใช้ค่าเดียวกันทุก material

                        MaterialId = bomLine.MaterialId,
                        UomId = bomLine.UomId,
                        BomQtyPer1Finished = bomLine.Quantity,
                        ScrapFactor = bomLine.ScrapFactor,
                        RequiredFromThisLine = requiredQty
                    });
                }
            }
        }

        // 7) สร้าง suggestions (เหมือนเดิม แต่แนบ Calc เข้าไป)
        var materialGroups =
            new List<(string SupplierId, string SupplierName, string ProductSkuId, string ProductSkuCode, string
                ProductName, string? UomId, string? UomCode, decimal TotalRequired, decimal PackCount, List<string>
                PoIds, decimal DraftOrderedQty)>();

        foreach (var po in pos)
        {
            var supplierName = po.Supplier?.Name?.Th ?? po.Supplier?.Name?.En ?? "";

            foreach (var pol in po.PurchaseOrderLines)
            {
                // ✅ FIX: Do NOT skip if not in requirements (Manual PO Support)
                // if (!materialRequirements.ContainsKey(pol.ProductSkuId))
                //    continue;

                var sku = await _db.ProductSkus.Include(s => s.Product)
                    .FirstOrDefaultAsync(s => s.Id == pol.ProductSkuId);
                var uom = await _db.UOMs.FirstOrDefaultAsync(u => u.Id == pol.UomId);
                var productName = sku?.Name?.Th ??
                                  sku?.Name?.En ?? sku?.Product?.Name?.Th ?? sku?.Product?.Name?.En ?? "";

                // ✅ Convert Aggregate SO Required Qty to the UOM used in this PO
                var rawReq = materialRequirements.TryGetValue(pol.ProductSkuId, out var r) ? r : 0;
                var targetUomId = pol.UomId;
                var sourceUomId = materialUoms.TryGetValue(pol.ProductSkuId, out var su) ? su : "";
                
                decimal actualRequired = rawReq;
                if (!string.IsNullOrEmpty(sourceUomId) && sourceUomId != targetUomId)
                {
                    var converted = await _uomConversionService.ConvertQuantityAsync(pol.ProductSkuId, sourceUomId, targetUomId, rawReq);
                    if (converted == null)
                    {
                         if (sourceUomId == "UOM-00008" && targetUomId == "UOM-00001") converted = rawReq / 1000m;
                         else if (sourceUomId == "UOM-00001" && targetUomId == "UOM-00008") converted = rawReq * 1000m;
                    }
                    actualRequired = converted ?? rawReq;
                }
                
                var actualPackCount = materialPackCounts.TryGetValue(pol.ProductSkuId, out var pc) ? pc : 0;
                var draftQty = pol.Quantity; 

                var index = materialGroups.FindIndex(g =>
                    g.SupplierId == po.SupplierId &&
                    g.ProductSkuId == pol.ProductSkuId &&
                    g.UomId == pol.UomId);
                
                if (index != -1)
                {
                    var g = materialGroups[index];
                    if (!g.PoIds.Contains(po.Id)) g.PoIds.Add(po.Id);
                    g.DraftOrderedQty += draftQty; 
                    materialGroups[index] = g;
                }
                else
                {
                    materialGroups.Add((
                        po.SupplierId,
                        supplierName,
                        pol.ProductSkuId,
                        sku?.SkuCode ?? "",
                        productName,
                        pol.UomId,
                        uom?.Code ?? "",
                        actualRequired,
                        actualPackCount,
                        new List<string> { po.Id },
                        draftQty
                    ));
                }
            }
        }

        // 7.1) ✅ FIX: Process remaining requirements that have NO DRAFT PO (Virtual Suggestions)
        // 7.1) ✅ FIX: Process remaining requirements that have NO DRAFT PO (Virtual Suggestions)
        // Also exclude if there is already a CONFIRMED or PRINTED PO for that item
        // var processedKeys = materialGroups.Select(g => g.ProductSkuId + "|" + g.UomId).ToHashSet();
        
        // Fetch Confirmed/Printed POs to exclude them from virtual suggestions
        var confirmedOrPrintedPos = await _db.PurchaseOrders
             .AsNoTracking()
             .Include(po => po.PurchaseOrderLines)
             .Where(po => po.OrderDate >= thaiOffsetUtc && po.OrderDate < endUtc && (po.Status == "CONFIRMED" || po.Status == "PRINTED"))
             .ToListAsync();

        Console.WriteLine($"[DEBUG-PO-DUMP] Found {confirmedOrPrintedPos.Count} Confirmed/Printed POs");
        foreach(var po in confirmedOrPrintedPos) {
            foreach(var l in po.PurchaseOrderLines) {
                 Console.WriteLine($"[DEBUG-PO-DUMP] PO {po.Id} ({po.Status}) Sku: {l.ProductSkuId} Qty: {l.Quantity} Uom: {l.UomId}");
            }
        }

        Console.WriteLine($"[DEBUG] Found {confirmedOrPrintedPos.Count} Confirmed/Printed POs for date {startUtc}");

        var missingReqs = new List<(string ProductSkuId, string UomId, decimal Required, decimal PackCount)>();

        // Pre-fetch stock levels for all materials to avoid N+1 queries
        var allMatIds = materialRequirements.Keys.ToList();
        var stockLevels = await _db.StockLots
            .Where(s => allMatIds.Contains(s.ProductSkuId) && (s.Status == "ACTIVE" || s.Status == "AVAILABLE") && s.Quantity > 0)
            .GroupBy(s => s.ProductSkuId)
            .Select(g => new { ProductSkuId = g.Key, TotalStock = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.ProductSkuId, x => x.TotalStock);

        // ✅ NEW: Pre-fetch Reject Stock if requested
        var rejectStockLevels = new Dictionary<string, decimal>();
        if (includeRejectForSkus != null && includeRejectForSkus.Length > 0)
        {
            Console.WriteLine("[DEBUG-SVC] Fetching Reject Stock...");
            rejectStockLevels = await _db.StockLots
                .Where(s => allMatIds.Contains(s.ProductSkuId) && s.IsReject == true && s.Quantity > 0)
                .GroupBy(s => s.ProductSkuId)
                .Select(g => new { ProductSkuId = g.Key, TotalStock = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.ProductSkuId, x => x.TotalStock);
        }

        foreach (var req in materialRequirements)
        {
            var matId = req.Key;
            var targetUomId = materialUoms.TryGetValue(matId, out var u) ? u : "";
            if (string.IsNullOrEmpty(targetUomId)) continue;
            
            var totalRequired = req.Value;
            decimal incomingStockConverted = 0; // ✅ Renamed from alreadyOrderedConverted

            // ✅ FIX: Calculate INCOMING STOCK (Ordered - Received) from Confirmed/Printed POs
            // Instead of counting total PO quantity, only count what hasn't been received yet
            foreach(var donePo in confirmedOrPrintedPos)
            {
               // ✅ Get total received quantity for this PO (using GoodsReceipts linked by PurchaseOrderId)
               var receivedQtyForPo = await _db.GoodsReceipts
                   .Where(gr => gr.PurchaseOrderId == donePo.Id)
                   .SelectMany(gr => gr.GoodsReceiptLines)
                   .Where(grl => grl.ProductSkuId == matId && grl.QualityStatus != "REJECTED")
                   .SumAsync(grl => (decimal?)grl.ReceivedQuantity) ?? 0m;

               // Note: receivedQtyForPo is in the UOM stored in GoodsReceiptLine.UomId
               // We need to convert it to targetUomId if different
               // But GoodsReceiptLine might have multiple UOMs for same ProductSkuId
               // Let's fetch them with UOM info for conversion

               var receivedLots = await _db.GoodsReceipts
                   .Where(gr => gr.PurchaseOrderId == donePo.Id)
                   .SelectMany(gr => gr.GoodsReceiptLines)
                   .Where(grl => grl.ProductSkuId == matId && grl.QualityStatus != "REJECTED")
                   .Select(grl => new { grl.ReceivedQuantity, grl.UomId })
                   .ToListAsync();

               decimal totalReceivedConverted = 0;
               foreach (var lot in receivedLots)
               {
                   decimal receivedQty = lot.ReceivedQuantity;
                   if (!string.IsNullOrEmpty(lot.UomId) && lot.UomId != targetUomId)
                   {
                       var converted = await _uomConversionService.ConvertQuantityAsync(matId, lot.UomId, targetUomId, receivedQty);
                       if (converted == null)
                       {
                           // Fallback
                           if (lot.UomId == "UOM-00001" && targetUomId == "UOM-00008") converted = receivedQty * 1000m;
                           else if (lot.UomId == "UOM-00008" && targetUomId == "UOM-00001") converted = receivedQty / 1000m;
                       }
                       receivedQty = converted ?? receivedQty;
                   }
                   totalReceivedConverted += receivedQty;
               }

               // ✅ Calculate PO total ordered quantity for this material
               decimal totalOrderedConverted = 0;
               foreach(var line in donePo.PurchaseOrderLines.Where(l => l.ProductSkuId == matId))
               {
                   decimal orderedQty = line.Quantity;
                   if (line.UomId != targetUomId)
                   {
                       var converted = await _uomConversionService.ConvertQuantityAsync(matId, line.UomId, targetUomId, orderedQty);
                       if (converted == null)
                       {
                           // Fallback
                           if (line.UomId == "UOM-00001" && targetUomId == "UOM-00008") converted = orderedQty * 1000m;
                           else if (line.UomId == "UOM-00008" && targetUomId == "UOM-00001") converted = orderedQty / 1000m;
                       }
                       orderedQty = converted ?? orderedQty;
                   }
                   totalOrderedConverted += orderedQty;
               }

               // ✅ Calculate INCOMING = Ordered - Received (only count what's still coming)
               var incomingForThisPo = Math.Max(0, totalOrderedConverted - totalReceivedConverted);

               incomingStockConverted += incomingForThisPo;

               if (incomingForThisPo > 0)
               {
                   Console.WriteLine($"[DEBUG]   -> PO {donePo.Id}: Ordered={totalOrderedConverted}, Received={totalReceivedConverted}, Incoming={incomingForThisPo} ({targetUomId})");
               }
               else
               {
                   Console.WriteLine($"[DEBUG]   -> PO {donePo.Id}: Fully Received ({totalReceivedConverted}/{totalOrderedConverted}) - Not Counted");
               }
            }
             
            // ✅ Calculate Available Stock (with UOM conversion)
            var stockLots = await _db.StockLots
                 .Where(s => s.ProductSkuId == matId && (s.Status == "ACTIVE" || s.Status == "AVAILABLE") && s.Quantity > 0)
                 .Select(s => new { s.Quantity, s.UomId, s.IsReject })
                 .ToListAsync();

            decimal stockConverted = 0;
            decimal rejectStockConverted = 0;

            foreach(var lot in stockLots.Where(l => l.IsReject != true))
            {
                decimal qty = lot.Quantity;
                if (!string.IsNullOrEmpty(lot.UomId) && lot.UomId != targetUomId)
                {
                     var c = await _uomConversionService.ConvertQuantityAsync(matId, lot.UomId, targetUomId, qty);
                      if (c == null)
                      {
                            // Fallback
                            if (lot.UomId == "UOM-00001" && targetUomId == "UOM-00008") c = qty * 1000m;
                            else if (lot.UomId == "UOM-00008" && targetUomId == "UOM-00001") c = qty / 1000m;
                        }
                     qty = c ?? qty;
                }
                stockConverted += qty;
            }

            // ✅ Include Reject Stock if requested
            if (includeRejectForSkus != null && includeRejectForSkus.Contains(matId))
            {
                foreach(var lot in stockLots.Where(l => l.IsReject == true))
                {
                    decimal qty = lot.Quantity;
                    if (!string.IsNullOrEmpty(lot.UomId) && lot.UomId != targetUomId)
                    {
                         var c = await _uomConversionService.ConvertQuantityAsync(matId, lot.UomId, targetUomId, qty);
                          if (c == null)
                          {
                                // Fallback
                                if (lot.UomId == "UOM-00001" && targetUomId == "UOM-00008") c = qty * 1000m;
                                else if (lot.UomId == "UOM-00008" && targetUomId == "UOM-00001") c = qty / 1000m;
                            }
                         qty = c ?? qty;
                    }
                    rejectStockConverted += qty;
                }
                stockConverted += rejectStockConverted;
                if (rejectStockConverted > 0)
                {
                    Console.WriteLine($"[DEBUG]   -> Including Reject Stock for {matId}: {rejectStockConverted}");
                }
            }

            Console.WriteLine($"[DEBUG] Req: {matId} ({targetUomId}) Needed:{totalRequired} - Stock:{stockConverted} - IncomingStock:{incomingStockConverted}");

            // Check if there is already a DRAFT for this item (handled in materialGroups)
            var inDraft = materialGroups.Any(g => g.ProductSkuId == matId && g.UomId == targetUomId);
            
            if (inDraft)
            {
                Console.WriteLine($"[DEBUG]   -> Skipped (In Draft)");
                continue;
            }

            // ✅ NET REQUIRED = TotalRequired - AvailableStock - IncomingStock
            var netRequired = totalRequired - stockConverted - incomingStockConverted;
            
            if (netRequired > 0.001m || totalRequired >= 0)
            {
               var totalPackCount = materialPackCounts.TryGetValue(matId, out var pc) ? pc : 0;
               var effectiveNet = Math.Max(0, netRequired);
               var netPackCount = totalRequired > 0 ? (effectiveNet / totalRequired) * totalPackCount : 0;
               missingReqs.Add((matId, targetUomId, totalRequired, netPackCount));
               Console.WriteLine($"[DEBUG]   -> Net Required: {netRequired} - Added to Suggestions");
            }
            else
            {
                Console.WriteLine($"[DEBUG]   -> Net Required: {netRequired} - Skipped (Sufficient Stock/Incoming)");
            }
        }
        
        if (missingReqs.Any())
        {
            var missingMatIds = missingReqs.Select(x => x.ProductSkuId).Distinct().ToList();

            // Find default suppliers (Preferred > CreatedAt)
            var suppliers = await _db.SupplierProducts
                .Include(sp => sp.Supplier)
                .Where(sp => missingMatIds.Contains(sp.ProductSkuId) && (sp.Active == true) && sp.DeletedAt == null)
                .OrderByDescending(sp => sp.IsPreferred)
                .ThenBy(sp => sp.CreatedAt)
                .ToListAsync();

            var supplierMap = suppliers
                .GroupBy(sp => sp.ProductSkuId)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var item in missingReqs)
            {
                var supplierId = "__MISSING__";
                var supplierName = "⚠ ไม่พบ Supplier";

                if (supplierMap.TryGetValue(item.ProductSkuId, out var sp))
                {
                    supplierId = sp.SupplierId;
                    supplierName = sp.Supplier != null 
                        ? (sp.Supplier.Name?.Th ?? sp.Supplier.Name?.En ?? "") 
                        : "";
                }

                // Fetch SKU/UOM info
                var sku = await _db.ProductSkus.Include(s => s.Product)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == item.ProductSkuId);
                
                var uom = await _db.UOMs.AsNoTracking().FirstOrDefaultAsync(u => u.Id == item.UomId);
                var productName = sku?.Name?.Th ??
                                  sku?.Name?.En ?? sku?.Product?.Name?.Th ?? sku?.Product?.Name?.En ?? "";

                // Add Virtual Entry
                materialGroups.Add((
                    supplierId,
                    supplierName,
                    item.ProductSkuId,
                    sku?.SkuCode ?? "",
                    productName,
                    item.UomId,
                    uom?.Code ?? "",
                    item.Required,    // ✅ Use Gross Demand (Stored in .Required)
                    item.PackCount,   
                    new List<string>(), 
                    0m                  
                ));
            }
        }

        var suggestions = new List<PurchaseOrderSuggestionDto>();
        var supplierGroups = materialGroups.GroupBy(g => new { g.SupplierId, g.SupplierName });

        foreach (var supplierGroup in supplierGroups)
        {
            var lineSuggestions = new List<PurchaseOrderLineSuggestionDto>();

            foreach (var material in supplierGroup)
            {
                var matId = material.ProductSkuId;
                var targetUomId = material.UomId;

               // 1. Calculate UOM-aware INCOMING STOCK from Confirmed/Printed POs (Ordered - Received)
                decimal incomingStockConverted = 0;
                if (matId.Contains("PRD-000019") || matId.Contains("PRD-000052")) 
                {
                    Console.WriteLine($"[DEBUG-GALA] Checking Galangal MatId: {matId} TargetUom: {targetUomId} Req: {material.TotalRequired}");
                }

                foreach (var donePo in confirmedOrPrintedPos)
                {
                   // ✅ Get total received quantity for this PO
                   var receivedLots = await _db.GoodsReceipts
                       .Where(gr => gr.PurchaseOrderId == donePo.Id)
                       .SelectMany(gr => gr.GoodsReceiptLines)
                       .Where(grl => grl.ProductSkuId == matId && grl.QualityStatus != "REJECTED")
                       .Select(grl => new { grl.ReceivedQuantity, grl.UomId })
                       .ToListAsync();

                   decimal totalReceivedConverted = 0;
                   foreach (var lot in receivedLots)
                   {
                       decimal receivedQty = lot.ReceivedQuantity;
                       if (!string.IsNullOrEmpty(lot.UomId) && lot.UomId != targetUomId)
                       {
                           var c = await _uomConversionService.ConvertQuantityAsync(matId, lot.UomId, targetUomId, receivedQty);
                           if (c == null)
                           {
                               if (lot.UomId == "UOM-00001" && targetUomId == "UOM-00008") c = receivedQty * 1000m;
                               else if (lot.UomId == "UOM-00008" && targetUomId == "UOM-00001") c = receivedQty / 1000m;
                           }
                           receivedQty = c ?? receivedQty;
                       }
                       totalReceivedConverted += receivedQty;
                   }

                    foreach (var line in donePo.PurchaseOrderLines.Where(l => l.ProductSkuId == matId))
                    {
                        decimal qty = line.Quantity;
                        if (!string.IsNullOrEmpty(line.UomId) && line.UomId != targetUomId)
                        {
                            var c = await _uomConversionService.ConvertQuantityAsync(matId, line.UomId, targetUomId, qty);
                            if (c == null)
                            {
                                if (line.UomId == "UOM-00001" && targetUomId == "UOM-00008") c = qty * 1000m;
                                else if (line.UomId == "UOM-00008" && targetUomId == "UOM-00001") c = qty / 1000m;
                            }
                            qty = c ?? 0;
                            if (matId.Contains("PRD-000019") || matId.Contains("PRD-000052")) 
                            {
                                Console.WriteLine($"[DEBUG-GALA]   -> Converted to {qty} {targetUomId}");
                            }
                        }
                        
                        // ✅ Calculate Incoming = Ordered - Received
                        var incomingForThisLine = Math.Max(0, qty - totalReceivedConverted);
                        incomingStockConverted += incomingForThisLine;
                    }
                }
                if (matId.Contains("PRD-000019") || matId.Contains("PRD-000052")) 
                {
                    Console.WriteLine($"[DEBUG-GALA]   => Total Incoming Stock: {incomingStockConverted}");
                }

                // 2. Calculate UOM-aware Available Stock
                decimal stockConverted = 0;
                var lotsList = await _db.StockLots
                    .Where(s => s.ProductSkuId == matId && (s.Status == "ACTIVE" || s.Status == "AVAILABLE") && s.Quantity > 0)
                    .Select(s => new { s.Quantity, s.UomId })
                    .ToListAsync();

                foreach (var lot in lotsList)
                {
                    decimal qty = lot.Quantity;
                    if (!string.IsNullOrEmpty(lot.UomId) && lot.UomId != targetUomId)
                    {
                        var c = await _uomConversionService.ConvertQuantityAsync(matId, lot.UomId, targetUomId, qty);
                        if (c == null)
                        {
                            if (lot.UomId == "UOM-00001" && targetUomId == "UOM-00008") c = qty * 1000m;
                            else if (lot.UomId == "UOM-00008" && targetUomId == "UOM-00001") c = qty / 1000m;
                        }
                        qty = c ?? 0;
                    }
                    stockConverted += qty;
                }

                // 3. Final Calculation: Suggested = Gross - Stock - IncomingStock
                var suggestedQty = Math.Max(0, material.TotalRequired - stockConverted - incomingStockConverted);
                
                if (suggestedQty > 0 || material.DraftOrderedQty > 0 || material.PoIds.Count > 0)
                {
                    var calc = new PurchaseOrderSuggestionCalcDto
                    {
                        FinishedGoods = finishedCalcMap.Values.ToList(),
                        MaterialSummary = new MaterialCalcSummaryDto
                        {
                            RequiredQuantity = material.TotalRequired,
                            CurrentStock = stockConverted, // ✅ Converted Stock
                            SuggestedQuantity = suggestedQty,
                            OrderedQuantity = material.DraftOrderedQty
                        },
                        MaterialContributions = materialContribs.TryGetValue(material.ProductSkuId, out var traces)
                            ? traces.OrderBy(t => t.SalesOrderLineId).ToList()
                            : new List<MaterialContributionDto>()
                    };

                    // ✅ FIX: Get ProductSku's base UOM and convert quantities
                    var materialSku = await _db.ProductSkus.AsNoTracking()
                        .FirstOrDefaultAsync(ps => ps.Id == material.ProductSkuId);
                    var baseUomId = materialSku?.UomId ?? material.UomId;
                    var baseUom = await _db.UOMs.AsNoTracking()
                        .FirstOrDefaultAsync(u => u.Id == baseUomId);

                    // Convert quantities from current UOM to base UOM
                    var displayRequired = material.TotalRequired;
                    var displayStock = stockConverted;
                    var displaySuggested = suggestedQty;
                    var displayAlreadyOrdered = incomingStockConverted; // ✅ Uses incoming stock
                    var displayDraftQty = material.DraftOrderedQty;

                    if (material.UomId != baseUomId)
                    {
                        var converted = await _uomConversionService.ConvertQuantityAsync(
                            material.ProductSkuId, material.UomId, baseUomId, material.TotalRequired);

                        if (converted.HasValue)
                        {
                            displayRequired = converted.Value;
                            
                            // 1. Convert Stock
                            var cStock = await _uomConversionService.ConvertQuantityAsync(matId, material.UomId, baseUomId, stockConverted);
                            if (cStock.HasValue) displayStock = cStock.Value;

                            // 2. Convert Already Ordered
                            var cDone = await _uomConversionService.ConvertQuantityAsync(matId, material.UomId, baseUomId, incomingStockConverted);
                            if (cDone.HasValue) displayAlreadyOrdered = cDone.Value;

                            // 3. Recalculate Display Suggested (ignore incoming stock)
                            displaySuggested = Math.Max(0, displayRequired - displayStock);
                        }
                        else
                        {
                            var fallback = TryStandardWeightConversion(material.UomId, baseUomId, material.TotalRequired);
                            if (fallback.HasValue)
                            {
                                displayRequired = fallback.Value;
                                
                                // Fallback stock
                                var fs = TryStandardWeightConversion(material.UomId, baseUomId, stockConverted);
                                if (fs.HasValue) displayStock = fs.Value;

                                // Fallback done
                                var fd = TryStandardWeightConversion(material.UomId, baseUomId, incomingStockConverted);
                                if (fd.HasValue) displayAlreadyOrdered = fd.Value;

                                displaySuggested = Math.Max(0, displayRequired - displayStock);
                            }
                        }
                        
                        // ✅ Convert Draft Qty too
                        if (material.DraftOrderedQty > 0)
                        {
                            var convertedDraft = await _uomConversionService.ConvertQuantityAsync(
                                material.ProductSkuId, material.UomId, baseUomId, material.DraftOrderedQty);
                             if (convertedDraft.HasValue) displayDraftQty = convertedDraft.Value;
                        }
                    }

                    // ✅ FIX: Override for UI Clarity (Net Demand View)
                    // User wants to see "Shortage" as the "Amount", and Stock as "0" if it's all used up.
                    if (displaySuggested > 0)
                    {
                        displayRequired = displaySuggested;
                        displayStock = 0;
                    }

                    // ✅ FIX: Determine IsManual and IsMissingRequirement correctly
                    // 1. IsMissingRequirement = No PO exists for this item yet (Virtual)
                    var isMissingRequirement = material.PoIds.Count == 0;
                    
                    // 2. IsManual = This line exists, BUT there is no SO demand for it
                    // material.TotalRequired > 0 means there is SOME SO demand.
                    var isManual = material.TotalRequired <= 0.001m;

                    // 3. ✅ NEW: IsCoveredByConfirmedPo = This material is already covered by CONFIRMED/PRINTED POs
                    // (incoming stock >= required) - show as "Info" in UI
                    var isCoveredByConfirmedPo = incomingStockConverted >= material.TotalRequired && material.TotalRequired > 0;

                    lineSuggestions.Add(new PurchaseOrderLineSuggestionDto
                    {
                        PurchaseOrderLineId = string.Join(",", material.PoIds),
                        ProductSkuId = material.ProductSkuId,
                        ProductSkuCode = material.ProductSkuCode,
                        ProductName = material.ProductName,
                        UomId = baseUomId,
                        UomCode = baseUom?.Code ?? "",
                        UomName = baseUom?.Name,

                        PackCount = material.PackCount,
                        RequiredQuantity = displayRequired,
                        CurrentStock = displayStock,
                        SuggestedQuantity = displaySuggested,
                        OrderedQuantity = material.DraftOrderedQty > 0 ? displayDraftQty : displaySuggested,

                        // ✅ แนบรายละเอียดการคำนวณเข้าไป
                        Calc = calc,
                        IsManual = isManual,
                        IsMissingRequirement = isMissingRequirement,
                        IsCoveredByConfirmedPo = isCoveredByConfirmedPo
                    });
                }
            }

            if (lineSuggestions.Count > 0)
            {
                // ✅ FIX: Populate SalesOrderIds from the actual Material Contributions (SO Demand)
                var linkedSoIds = lineSuggestions
                    .SelectMany(l => l.Calc?.MaterialContributions ?? new List<MaterialContributionDto>())
                    .Select(c => c.SalesOrderId)
                    .Distinct()
                    .OrderBy(id => id)
                    .ToList();

                suggestions.Add(new PurchaseOrderSuggestionDto
                {
                    PurchaseOrderId = string.Join(",", supplierGroup.SelectMany(g => g.PoIds).Distinct()),
                    SupplierId = supplierGroup.Key.SupplierId,
                    SupplierName = supplierGroup.Key.SupplierName,
                    OrderDate = startUtc,
                    SalesOrderIds = linkedSoIds,
                    Lines = lineSuggestions
                });
            }
        }

        // ✅ NEW: Get Finished Goods with Reject Stock
        var mainFgIds = totalDemandByProduct.Keys.ToList();
        var mainFgReject = await GetFinishedGoodsWithRejectStockAsync(mainFgIds);
        
        // Fill TotalDemand values
        foreach (var fg in mainFgReject)
        {
            if (totalDemandByProduct.TryGetValue(fg.ProductSkuId, out var demand))
                fg.TotalDemand = demand;
        }

        return new PurchaseOrderSuggestionsResponseDto
        {
            Date = startUtc,
            Suggestions = suggestions,
            FinishedGoodsWithRejectStock = mainFgReject
        };
    }

    /// <summary>
    /// ✅ Helper: Query Finished Goods ที่มี Reject Stock พร้อมใช้งาน
    /// </summary>
    private async Task<List<FinishedGoodRejectStockDto>> GetFinishedGoodsWithRejectStockAsync(List<string> finishedGoodSkuIds)
    {
        if (finishedGoodSkuIds == null || finishedGoodSkuIds.Count == 0)
            return new List<FinishedGoodRejectStockDto>();

        // Query Reject Stock for each Finished Good
        var rejectStocks = await _db.StockLots
            .Where(lot => finishedGoodSkuIds.Contains(lot.ProductSkuId) 
                       && lot.IsReject == true 
                       && lot.Quantity > 0)
            .GroupBy(lot => lot.ProductSkuId)
            .Select(g => new { ProductSkuId = g.Key, TotalQuantity = g.Sum(x => x.Quantity) })
            .ToListAsync();

        if (rejectStocks.Count == 0)
            return new List<FinishedGoodRejectStockDto>();

        // Fetch product info
        var skuIds = rejectStocks.Select(x => x.ProductSkuId).ToList();
        var skuInfos = await _db.ProductSkus
            .Include(ps => ps.Product)
            .Where(ps => skuIds.Contains(ps.Id))
            .Select(ps => new {
                ps.Id,
                ps.SkuCode,
                ProductName = ps.Name ?? ps.Product.Name,
                ps.UomId
            })
            .ToListAsync();

        var uomIds = skuInfos.Where(x => x.UomId != null).Select(x => x.UomId!).Distinct().ToList();
        var uoms = await _db.UOMs.Where(u => uomIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u);

        var result = new List<FinishedGoodRejectStockDto>();
        foreach (var rs in rejectStocks)
        {
            var info = skuInfos.FirstOrDefault(x => x.Id == rs.ProductSkuId);
            var uom = info?.UomId != null && uoms.TryGetValue(info.UomId, out var u) ? u : null;

            result.Add(new FinishedGoodRejectStockDto
            {
                ProductSkuId = rs.ProductSkuId,
                ProductSkuCode = info?.SkuCode,
                ProductName = info?.ProductName?.Th ?? info?.ProductName?.En,
                UomId = info?.UomId,
                UomCode = uom?.Code,
                RejectStockQuantity = rs.TotalQuantity,
                TotalDemand = 0 // Will be filled by caller if needed
            });
        }

        return result;
    }

    private async Task<List<PurchaseOrderSuggestionDto>> BuildVirtualSuggestionsFromConfirmedSalesAsync(
        DateOnly date,
        List<Models.SalesOrder> allSalesOrders,
        List<Models.SalesOrder> newSalesOrders,
        string[]? includeRejectForSkus = null)
    {
        // ✅ CRITICAL: Use same date range as main flow (Thailand timezone offset)
        // Main flow: thaiOffsetUtc = date 00:00 - 7 hours (to get UTC for Thailand midnight)
        var thaiOffsetUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc).AddHours(-7);
        var endUtc = thaiOffsetUtc.AddDays(1);

        if (allSalesOrders == null || allSalesOrders.Count == 0)
            return new List<PurchaseOrderSuggestionDto>();

        var nowUtc = DateTime.UtcNow;
        Console.WriteLine("TESt PASSED NOWUTC");
        // ✅ ALL lines for CALCULATION (TotalDemand)
        var allLines = allSalesOrders.SelectMany(x => x.SalesOrderLines).ToList();
        if (allLines.Count == 0)
            return new List<PurchaseOrderSuggestionDto>();

        // ✅ NEW lines for DISPLAY (PackCount, RequiredQuantity)
        var newLines = newSalesOrders.SelectMany(x => x.SalesOrderLines).ToList();

        // ✅ If no new SalesOrders to process, return empty (all SOs already have POs)
        if (newSalesOrders.Count == 0 || newLines.Count == 0)
            return new List<PurchaseOrderSuggestionDto>();

        // 1) คำนวณ shortfall ของ Finished goods (หัก pending deliveries) "ตามแนว confirm"
        //    แล้วค่อยแตกเป็นวัตถุดิบด้วย BOM โดยแปลง UOM เป็น base ก่อน
        var finishedSkuIds = allLines.Select(l => l.ProductSkuId).Distinct().ToList();

        // 2) ดึง BOM (ACTIVE + effective range) เหมือน confirm :contentReference[oaicite:2]{index=2}
        var boms = await _db.Boms
            .Include(b => b.BomLines)
            .Where(b =>
                finishedSkuIds.Contains(b.ProductSkuId) &&
                b.Status == "ACTIVE" &&
                (b.EffectiveDate == null || b.EffectiveDate <= nowUtc) &&
                (b.ExpiryDate == null || b.ExpiryDate >= nowUtc))
            .ToListAsync();

        var bomLinesByProductSku = boms
            .GroupBy(b => b.ProductSkuId)
            .ToDictionary(g => g.Key, g => g.SelectMany(x => x.BomLines).ToList());

        // ถ้าขาด BOM: ให้ทำเหมือน confirm (บังคับแก้ BOM ให้ครบ)
        var missingBoms = finishedSkuIds.Where(id => !bomLinesByProductSku.ContainsKey(id)).ToList();
        if (missingBoms.Count > 0)
        {
            var codes = await _db.ProductSkus
                .Where(ps => missingBoms.Contains(ps.Id))
                .Select(ps => ps.SkuCode)
                .ToListAsync();

            throw new InvalidOperationException(
                $"ไม่พบ BOM สำหรับสินค้า: {string.Join(", ", codes)} (ProductSkuId: {string.Join(", ", missingBoms)})");
        }

        // ✅ Pre-fetch IsNew context
        var newSalesOrderIds = newSalesOrders.Select(so => so.Id).ToHashSet();

        // ✅ NEW: Aggregate Total Demand per Product FIRST (same as main flow)
        var totalDemandByProduct = new Dictionary<string, decimal>();
        var linesByProduct = new Dictionary<string, List<(SalesOrderLine Line, bool IsNew)>>();

        foreach (var so in allSalesOrders)
        {
            var isNew = newSalesOrderIds.Contains(so.Id);
            foreach (var line in so.SalesOrderLines)
            {
                if (!totalDemandByProduct.ContainsKey(line.ProductSkuId))
                {
                    totalDemandByProduct[line.ProductSkuId] = 0;
                    linesByProduct[line.ProductSkuId] = new List<(SalesOrderLine, bool)>();
                }
                totalDemandByProduct[line.ProductSkuId] += line.Quantity;
                linesByProduct[line.ProductSkuId].Add((line, isNew));
            }
        }

        Console.WriteLine($"[DEBUG-VIRTUAL] Total Demand Summary:");
        foreach (var (productSkuId, demand) in totalDemandByProduct)
        {
            Console.WriteLine($"[DEBUG-VIRTUAL]   Product={productSkuId}, TotalDemand={demand}");
        }

        // ✅ Calculate Available Stock per Product (with Reserved Stock logic)
        // Use startUtc and endUtc directly (already in UTC for the selected date)
        var shortageByProduct = new Dictionary<string, decimal>();

        foreach (var (productSkuId, totalDemand) in totalDemandByProduct)
        {
            var finishedStock = await _db.StockLots
                .Where(lot => lot.ProductSkuId == productSkuId && lot.Status == "AVAILABLE")
                .SumAsync(lot => lot.Quantity);

            if (includeRejectForSkus != null && includeRejectForSkus.Contains(productSkuId))
            {
                var rjStock = await _db.StockLots
                    .Where(lot => lot.ProductSkuId == productSkuId && lot.IsReject == true && lot.Quantity > 0)
                    .SumAsync(lot => lot.Quantity);
                finishedStock += rjStock;
            }

            var pendingDeliveries = await _db.DeliveryOrderLines
                .Where(dol => dol.ProductSkuId == productSkuId)
                .Include(dol => dol.DeliveryOrder)
                .Where(dol => dol.DeliveryOrder.Status != "DELIVERED")
                .SumAsync(dol => dol.OrderedQuantity);

            // ✅ NEW: Calculate Reserved Stock (Confirmed SOs from OTHER dates)
            // Using same date range as main flow (thaiOffsetUtc to endUtc)
            var totalReservedForOtherSOs = await (
                from sol in _db.SalesOrderLines
                join so in _db.SalesOrders on sol.OrderId equals so.Id
                where sol.ProductSkuId == productSkuId
                    && so.Status == "CONFIRMED"
                    && (so.OrderDate < thaiOffsetUtc || so.OrderDate >= endUtc)
                select sol.Quantity
            ).SumAsync();

            var availableForDelivery = Math.Max(0, finishedStock - pendingDeliveries - totalReservedForOtherSOs);
            var shortage = Math.Max(0, totalDemand - availableForDelivery);

            Console.WriteLine($"[DEBUG-VIRTUAL] Product {productSkuId}: Stock={finishedStock}, PendingDelivery={pendingDeliveries}, Reserved={totalReservedForOtherSOs}, Available={availableForDelivery}, Demand={totalDemand}, Shortage={shortage}");

            if (shortage > 0)
                shortageByProduct[productSkuId] = shortage;
        }

        // 3) แตก material requirements with IsNew flag
        var materialReq =
            new List<(string MaterialId, string UomId, decimal RequiredQty, decimal PackCount, bool IsNew)>();

        foreach (var (productSkuId, shortage) in shortageByProduct)
        {
            var bomLines = bomLinesByProductSku[productSkuId];
            
            // Get first line to determine UOM (all lines for same product should have same UOM)
            var sampleLine = linesByProduct[productSkuId].First().Line;
            var isNew = linesByProduct[productSkuId].Any(x => x.IsNew); // IsNew if ANY line is new

            // ✅ DEBUG: Log UOM values
            Console.WriteLine(
                $"[DEBUG BOM] ProductSkuId={productSkuId}, SalesUomId={sampleLine.UomId}, Shortfall={shortage}");


            // ✅ FIX: Unify PackCount Calculation (same as main path)
            decimal finalPackCount = shortage;
            bool conversionFound = false;

            // ดึง base UOM ของ finished product
            var finishedProduct =
                await _db.ProductSkus.AsNoTracking().FirstOrDefaultAsync(ps => ps.Id == productSkuId);

            // Check if finished product UOM is weight-based (gram/kg)
            bool finishedUomIsWeight = IsWeightBasedUom(finishedProduct?.UomId);
            Console.WriteLine(
                $"[DEBUG BOM] FinishedProduct BaseUOM={finishedProduct?.UomId}, FinishedIsWeight={finishedUomIsWeight}, SalesUomDifferent={finishedProduct?.UomId != sampleLine.UomId}");

            if (finishedProduct != null && finishedProduct.UomId != sampleLine.UomId) // UOMs are different
            {
                // ✅ FIX: If finished product UOM is weight-based (gram), DON'T use direct conversion
                // because it will return weight (10000g) instead of pack count (250)
                // Skip to BOM-based calculation instead
                if (!finishedUomIsWeight)
                {
                    // Attempt 1: Direct Conversion (only if finished UOM is count-based like "pack" or "head")
                    var directPack = await _uomConversionService.ConvertQuantityAsync(
                        productSkuId, sampleLine.UomId, finishedProduct.UomId, shortage);

                    Console.WriteLine($"[DEBUG BOM] DirectConversion={directPack}");

                    if (directPack.HasValue)
                    {
                        finalPackCount = directPack.Value;
                        conversionFound = true;
                    }
                }
                else
                {
                    Console.WriteLine($"[DEBUG BOM] Skipping DirectConversion (FinishedUOM is weight-based)");
                }

                // Attempt 2: Infer from BOM (use weight-based material ONLY)
                if (!conversionFound)
                {
                    // ✅ FIX: Sort BOM lines to prioritize weight-based materials (gram/kg)
                    // Skip count-based materials (bag, pack) for pack count calculation
                    var sortedBomLines = bomLines
                        .OrderByDescending(bl => IsWeightBasedUom(bl.UomId)) // Weight-based first
                        .ToList();

                    foreach (var bomLine in sortedBomLines)
                    {
                        // ✅ FIX: Only use weight-based BOM lines for pack count calculation
                        if (!IsWeightBasedUom(bomLine.UomId))
                        {
                            Console.WriteLine(
                                $"[DEBUG BOM] Skipping BomLine (not weight-based): MaterialId={bomLine.MaterialId}, BomUomId={bomLine.UomId}");
                            continue;
                        }

                        Console.WriteLine(
                            $"[DEBUG BOM] BomLine: MaterialId={bomLine.MaterialId}, BomUomId={bomLine.UomId}, BomQty={bomLine.Quantity}");

                        // Try conversion using material's UOM configs first
                        var convertedQty = await _uomConversionService.ConvertQuantityAsync(
                            bomLine.MaterialId, sampleLine.UomId, bomLine.UomId, shortage);

                        Console.WriteLine($"[DEBUG BOM] MaterialConversion={convertedQty}");

                        // ✅ FIX: Fallback to standard weight conversion if service returns null
                        if (!convertedQty.HasValue)
                        {
                            convertedQty = TryStandardWeightConversion(sampleLine.UomId, bomLine.UomId, shortage);
                            Console.WriteLine(
                                $"[DEBUG BOM] FallbackConversion (from={sampleLine.UomId}, to={bomLine.UomId}) = {convertedQty}");
                        }

                        if (convertedQty.HasValue && bomLine.Quantity > 0)
                        {
                            finalPackCount = convertedQty.Value / bomLine.Quantity;
                            Console.WriteLine(
                                $"[DEBUG BOM] FINAL PackCount = {finalPackCount} ({convertedQty} / {bomLine.Quantity})");
                            conversionFound = true;
                            break;
                        }
                    }
                }
            }

            Console.WriteLine($"[DEBUG BOM] ====> FinalPackCount={finalPackCount}, ConversionFound={conversionFound}");

            foreach (var bomLine in bomLines)
            {
                // All lines use the same pack count
                var linePackCount = finalPackCount;
                var req = bomLine.Quantity * linePackCount;

                if (bomLine.ScrapFactor.HasValue)
                {
                    req *= (1 + bomLine.ScrapFactor.Value / 100m);
                }

                // ✅ Round up ONLY for packaging materials
                var material = await _db.ProductSkus.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == bomLine.MaterialId);

                if (material?.ProductType == "PACKAGING_MATERIAL")
                {
                    req = Math.Ceiling(req);
                }

                materialReq.Add((bomLine.MaterialId, bomLine.UomId, req, linePackCount, isNew));
                Console.WriteLine($"[MATERIAL-REQ] Added: {bomLine.MaterialId} Qty={req:F2}");
            }
        }

        // 🔍 DEBUG: Log materialReq before aggregation
        Console.WriteLine($"[DEBUG] ===== materialReq.Count = {materialReq.Count} =====");
        Console.Out.Flush();

        if (materialReq.Count == 0)
            return new List<PurchaseOrderSuggestionDto>();

        // 4) รวมซ้ำ (MaterialId + UomId)
        var aggregated = materialReq
            .GroupBy(x => new { x.MaterialId, x.UomId })
            .Select(g => new
            {
                g.Key.MaterialId,
                g.Key.UomId,
                TotalRequired = g.Sum(x => x.RequiredQty),
                NewRequired = g.Sum(x => x.IsNew ? x.RequiredQty : 0m),
                PackCount = g.Sum(x => x.PackCount)
            })
            .ToList();

        // 🔍 DEBUG: Log aggregated
        Console.WriteLine($"[DEBUG] ===== aggregated.Count = {aggregated.Count} =====");
        foreach (var ag in aggregated)
        {
            Console.WriteLine($"    -> {ag.MaterialId} Required={ag.TotalRequired:F2} (New={ag.NewRequired:F2})");
        }

        Console.Out.Flush();

        // (Removed global displayRatio - calculated per material now)

        // 5) หา supplier ของ material (รองรับ supplier_products.product_sku_id เป็น ID หรือ SKU Code) เหมือน confirm :contentReference[oaicite:4]{index=4}
        var materialIds = aggregated.Select(x => x.MaterialId).Distinct().ToList();
        var supplierByMaterial = await ResolveSupplierByMaterialAsync(materialIds, nowUtc);

        // 6) สร้าง suggestion lines (Required/Stock/Suggested)
        //    ใช้ stock ของ raw material จาก stock service (เหมือน confirm) :contentReference[oaicite:5]{index=5}
        var uomMap = await _db.UOMs.AsNoTracking()
            .Where(u => aggregated.Select(a => a.UomId).Distinct().Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u);

        var skuMap = await _db.ProductSkus.AsNoTracking()
            .Where(ps => materialIds.Contains(ps.Id))
            .ToDictionaryAsync(ps => ps.Id, ps => ps);

        // group by supplier
        var groupedBySupplier = new Dictionary<string, List<PurchaseOrderLineSuggestionDto>>();
        var supplierNames = new Dictionary<string, string>();

        // 🔍 DEBUG: Log aggregated materials BEFORE loop
        Console.WriteLine($"[PO-DEBUG] aggregated.Count = {aggregated.Count}");
        foreach (var m in aggregated)
        {
            var name = skuMap.TryGetValue(m.MaterialId, out var sk) ? sk?.Name?.Th : "?";
            Console.WriteLine($"    -> {m.MaterialId} ({name}) Required={m.TotalRequired}");
        }

        foreach (var mat in aggregated)
        {
            // ✅ Get current stock
            var stock = await _stockLotService.GetAvailableStockAsync(mat.MaterialId);
            var currentStock = stock?.TotalQuantity ?? 0m;

            // ✅ Get Reject Stock
            var rejectStockQty = await _stockLotService.GetRejectStockAsync(mat.MaterialId);

            // ✅ FIX: Get ACTUAL pending PO quantities (ordered - received)
            // Sum (OrderedQuantity - ReceivedQuantity) for each PO line
            var pendingPurchaseOrders = await _db.PurchaseOrderLines
                .AsNoTracking()
                .Include(pol => pol.PurchaseOrder)
                .Where(pol => pol.ProductSkuId == mat.MaterialId
                              && (pol.PurchaseOrder.Status == "CONFIRMED" || pol.PurchaseOrder.Status == "PRINTED"))
                .Select(pol => new
                {
                    pol.Quantity,
                    // Get received quantity from GoodsReceiptLines (any status except REJECTED)
                    ReceivedQty = _db.GoodsReceiptLines
                        .Where(grl => grl.PoLineId == pol.Id && grl.QualityStatus != "REJECTED")
                        .Sum(grl => (decimal?)grl.ReceivedQuantity) ?? 0m
                })
                .SumAsync(x => (decimal?)(x.Quantity - x.ReceivedQty)) ?? 0m;

            // Ensure pending doesn't go negative
            pendingPurchaseOrders = Math.Max(0, pendingPurchaseOrders);

            // ✅ FIX: Convert mat.TotalRequired to BASE UOM before calculation
            // Stock and PendingPO are already in BASE UOM (from PO lines and StockLots)
            var sku = skuMap.TryGetValue(mat.MaterialId, out var s) ? s : null;
            var baseUomId = sku?.UomId ?? mat.UomId;
            var requiredInBaseUom = mat.TotalRequired;
            var newRequiredInBaseUom = mat.NewRequired;

            // Convert if BOM UOM != Base UOM
            if (mat.UomId != baseUomId)
            {
                var converted = await _uomConversionService.ConvertQuantityAsync(
                    mat.MaterialId, mat.UomId, baseUomId, mat.TotalRequired);
                if (converted.HasValue)
                {
                    requiredInBaseUom = converted.Value;
                    // Also convert NewRequired for display
                    var convertedNew = await _uomConversionService.ConvertQuantityAsync(
                        mat.MaterialId, mat.UomId, baseUomId, mat.NewRequired);
                    newRequiredInBaseUom = convertedNew ?? mat.NewRequired;
                }
                else
                {
                    // Fallback to standard weight conversion (g->kg, etc.)
                    var fallback = TryStandardWeightConversion(mat.UomId, baseUomId, mat.TotalRequired);
                    if (fallback.HasValue)
                    {
                        requiredInBaseUom = fallback.Value;
                        var fallbackNew = TryStandardWeightConversion(mat.UomId, baseUomId, mat.NewRequired);
                        newRequiredInBaseUom = fallbackNew ?? mat.NewRequired;
                    }
                }
            }

            // ✅ FORMULA: TotalDemand - Stock - PendingPO = ToOrder (ALL in base UOM now)
            var availableSupply = currentStock + pendingPurchaseOrders;
            // NOTE: We do NOT include rejectStockQty in availableSupply by default. 
            // The frontend will toggle it.
            if (includeRejectForSkus != null && includeRejectForSkus.Contains(mat.MaterialId))
            {
                availableSupply += rejectStockQty;
            }
            
            var suggested = Math.Max(0, requiredInBaseUom - availableSupply);

            // 🔍 DEBUG: Log calculation for ALL materials (including skipped)
            var skuName = skuMap.TryGetValue(mat.MaterialId, out var skuTemp) ? skuTemp?.Name?.Th : "?";
            Console.WriteLine($"[PO-SUGGESTION] {mat.MaterialId} ({skuName})");
            Console.WriteLine(
                $"    Required={requiredInBaseUom} (Base UOM), Stock={currentStock}, Rejects={rejectStockQty}, PendingPO={pendingPurchaseOrders}");
            Console.WriteLine(
                $"    Available={availableSupply}, Suggested={suggested} --> {(suggested <= 0 && requiredInBaseUom <= 0 ? "SKIPPED" : "OK (Info)")}");

            if (suggested <= 0 && requiredInBaseUom <= 0) continue;

            var hasSupplier = supplierByMaterial.TryGetValue(mat.MaterialId, out var sp);
            var supplierId = hasSupplier ? sp.SupplierId : "__MISSING__";

            if (!groupedBySupplier.ContainsKey(supplierId))
                groupedBySupplier[supplierId] = new List<PurchaseOrderLineSuggestionDto>();

            if (!supplierNames.ContainsKey(supplierId))
            {
                if (supplierId == "__MISSING__")
                {
                    supplierNames[supplierId] = "⚠ ไม่พบ Supplier";
                }
                else
                {
                    var supName = await _db.Suppliers.AsNoTracking()
                        .Where(s => s.Id == supplierId)
                        .Select(s => s.Name)
                        .FirstOrDefaultAsync();

                    supplierNames[supplierId] = supName?.Th ?? supName?.En ?? "";
                }
            }


            // 🔍 DEBUG: Log calculation for each material
            Console.WriteLine($"[PO-SUGGESTION] Material: {mat.MaterialId} ({sku?.Name?.Th ?? "?"})");
            Console.WriteLine(
                $"    TotalRequired: {requiredInBaseUom}, Stock: {currentStock}, Rejects: {rejectStockQty}");
            Console.WriteLine($"    AvailableSupply: {availableSupply}, Suggested: {suggested}");
            Console.WriteLine($"    --> INCLUDED");

            // ✅ Use ProductSku's base UOM for display (already calculated above)
            var baseUom = await _db.UOMs.AsNoTracking().FirstOrDefaultAsync(u => u.Id == baseUomId);

            // Convert quantities for display (already in base UOM after early conversion)
            var convertedRequired = requiredInBaseUom;
            var convertedStock = currentStock;
            var convertedReject = rejectStockQty; // Assume stock is always in base UOM
            var convertedSuggested = suggested;

            // Try to convert if UOMs are different
            if (mat.UomId != baseUomId)
            {
                // Try UomConversionService first
                var converted = await _uomConversionService.ConvertQuantityAsync(
                    mat.MaterialId, mat.UomId, baseUomId, mat.TotalRequired);

                if (converted.HasValue)
                {
                    convertedRequired = converted.Value;
                    // ✅ Use availableSupply (Stock + PendingPO)
                    convertedSuggested = Math.Max(0, convertedRequired - availableSupply);
                }
                else
                {
                    // Fallback to standard weight conversion
                    var fallback = TryStandardWeightConversion(mat.UomId, baseUomId, mat.TotalRequired);
                    if (fallback.HasValue)
                    {
                        convertedRequired = fallback.Value;
                        // ✅ Use availableSupply (Stock + PendingPO)
                        convertedSuggested = Math.Max(0, convertedRequired - availableSupply);
                    }
                }
            }

            var productName = sku?.Name?.Th ?? sku?.Name?.En ?? "";

            // ✅ DISPLAY: Calculate ratio per material to show portion from NEW SOs
            var displayRatio = mat.TotalRequired > 0 ? mat.NewRequired / mat.TotalRequired : 1m;

            groupedBySupplier[supplierId].Add(new PurchaseOrderLineSuggestionDto
            {
                PurchaseOrderLineId = null, // virtual
                ProductSkuId = mat.MaterialId,
                ProductSkuCode = sku?.SkuCode ?? "",
                ProductName = productName,
                UomId = baseUomId,
                UomCode = baseUom?.Code ?? "",
                UomName = baseUom?.Name,
                // ✅ DISPLAY: Use displayRatio to show only NEW SO requirements
                PackCount = mat.PackCount * displayRatio,
                RequiredQuantity = convertedRequired * displayRatio,
                CurrentStock = convertedStock,
                RejectStockQuantity = convertedReject, // Send raw reject amount
                SuggestedQuantity = convertedSuggested,
                OrderedQuantity = convertedSuggested
            });
        }

        // 7) สร้าง PurchaseOrderSuggestionDto list (รูปแบบเดียวกับ po_supplier)
        var suggestions = new List<PurchaseOrderSuggestionDto>();

        foreach (var kv in groupedBySupplier)
        {
            var supplierId = kv.Key;
            var lines = kv.Value;

            if (lines.Count == 0) continue;

            suggestions.Add(new PurchaseOrderSuggestionDto
            {
                PurchaseOrderId = null, // virtual PO (ยังไม่สร้างใน DB)
                SupplierId = supplierId == "__MISSING__" ? "" : supplierId,
                SupplierName = supplierNames.GetValueOrDefault(supplierId, ""),
                OrderDate = thaiOffsetUtc,
                // ✅ NEW: Include SalesOrderIds for tracking after confirm (only NEW SOs)
                SalesOrderIds = newSalesOrders.Select(so => so.Id).ToList(),
                Lines = lines
            });
        }

        return suggestions;
    }

    private async Task<Dictionary<string, SupplierProduct>> ResolveSupplierByMaterialAsync(
        List<string> materialIds,
        DateTime nowUtc)
    {
        if (materialIds == null || materialIds.Count == 0)
            return new Dictionary<string, SupplierProduct>();

        // ดึง sku codes ของ materials
        var materialSkuCodes = await _db.ProductSkus
            .Where(ps => materialIds.Contains(ps.Id))
            .Select(ps => new { ps.Id, ps.SkuCode })
            .ToListAsync();

        var skuCodeToIdMap = materialSkuCodes.ToDictionary(x => x.SkuCode, x => x.Id);
        var allSkuCodes = materialSkuCodes.Select(x => x.SkuCode).ToList();

        // Query supplier_products (รองรับทั้ง product_sku_id เป็น ID หรือ SKU Code)
        var supplierProductsRaw = await _db.SupplierProducts
            .Where(sp =>
                (materialIds.Contains(sp.ProductSkuId) || allSkuCodes.Contains(sp.ProductSkuId)) &&
                (sp.Active == null || sp.Active == true) &&
                sp.EffectiveFrom <= nowUtc &&
                (sp.EffectiveTo == null || sp.EffectiveTo >= nowUtc) &&
                sp.DeletedAt == null)
            .ToListAsync();

        // แปลง SKU Code -> ProductSkuId (ถ้าจำเป็น)
        var supplierProducts = supplierProductsRaw
            .Select(sp =>
            {
                var isSkuCode = allSkuCodes.Contains(sp.ProductSkuId);
                if (isSkuCode && skuCodeToIdMap.TryGetValue(sp.ProductSkuId, out var actualId))
                {
                    return new SupplierProduct
                    {
                        Id = sp.Id,
                        SupplierId = sp.SupplierId,
                        ProductSkuId = actualId,
                        SupplierProductCode = sp.SupplierProductCode,
                        SupplierProductName = sp.SupplierProductName,
                        UomId = sp.UomId,
                        UnitPrice = sp.UnitPrice,
                        Currency = sp.Currency,
                        MinOrderQty = sp.MinOrderQty,
                        LeadTimeDays = sp.LeadTimeDays,
                        IsPreferred = sp.IsPreferred,
                        Active = sp.Active,
                        EffectiveFrom = sp.EffectiveFrom,
                        EffectiveTo = sp.EffectiveTo,
                        Notes = sp.Notes,
                        CreatedAt = sp.CreatedAt,
                        UpdatedAt = sp.UpdatedAt,
                        DeletedAt = sp.DeletedAt,
                        CreatedBy = sp.CreatedBy,
                        UpdatedBy = sp.UpdatedBy
                    };
                }

                return sp;
            })
            .ToList();

        // เลือก 1 supplier ต่อ material (preferred ก่อน แล้ว created_at เก่าก่อน) :contentReference[oaicite:6]{index=6}
        return supplierProducts
            .GroupBy(sp => sp.ProductSkuId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.IsPreferred == true)
                    .ThenBy(x => x.CreatedAt)
                    .First());
    }


    /// <summary>
    /// ✅ ดึงข้อมูลของพร้อมส่ง (stock เพียงพอ)
    /// </summary>
    public async Task<ReadyToShipResponseDto> GetReadyToShipAsync(DateOnly date)
    {
        var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);

        // หา Sales Orders ที่ CONFIRMED ในวันที่กำหนด
        var salesOrders = await _db.SalesOrders
            .Include(so => so.SalesOrderLines)
            .Include(so => so.Customer)
            .Where(so => so.OrderDate >= startUtc && so.OrderDate < endUtc && so.Status == "CONFIRMED")
            .ToListAsync();

        if (salesOrders.Count == 0)
        {
            return new ReadyToShipResponseDto
            {
                Date = startUtc,
                SalesOrders = new List<ReadyToShipOrderDto>()
            };
        }

        var readyToShipOrders = new List<ReadyToShipOrderDto>();

        foreach (var so in salesOrders)
        {
            var readyToShipLines = new List<ReadyToShipLineDto>();

            foreach (var line in so.SalesOrderLines)
            {
                // ✅ เช็ค stock ทั้งหมด (aggregate view)
                var currentStock = await _db.StockLots
                    .Where(sl => sl.ProductSkuId == line.ProductSkuId && sl.Status == "AVAILABLE")
                    .SumAsync(sl => sl.Quantity);

                // เช็คว่ามี production batch ที่ยังไม่ได้ deliver หรือไม่
                var productionBatches = await _db.ProductionBatches
                    .Include(pb => pb.ProductionOrder)
                    .Where(pb => pb.ProductionOrder.ProductSkuId == line.ProductSkuId &&
                                 pb.Status != "DELIVERED")
                    .ToListAsync();

                // ✅ เช็ค delivery orders ที่รอส่งของทุก SO (aggregate view)
                var pendingDeliveries = await _db.DeliveryOrderLines
                    .Include(dol => dol.DeliveryOrder)
                    .Where(dol => dol.ProductSkuId == line.ProductSkuId
                                  && dol.DeliveryOrder.Status != "DELIVERED")
                    .SumAsync(dol => dol.OrderedQuantity);

                // คำนวณของที่ส่งได้จริง (stock - pending deliveries)
                var availableForDelivery = Math.Max(0, currentStock - pendingDeliveries);
                var maxDeliverable = Math.Min(line.Quantity, availableForDelivery);
                var isFullyAvailable = maxDeliverable >= line.Quantity;

                // ดึงข้อมูล product sku
                var sku = await _db.ProductSkus
                    .Include(s => s.Product)
                    .FirstOrDefaultAsync(s => s.Id == line.ProductSkuId);

                var uom = await _db.UOMs.FirstOrDefaultAsync(u => u.Id == line.UomId);
                var productName = sku?.Name?.Th ??
                                  sku?.Name?.En ?? sku?.Product?.Name?.Th ?? sku?.Product?.Name?.En ?? "";

                readyToShipLines.Add(new ReadyToShipLineDto
                {
                    SalesOrderLineId = line.Id,
                    ProductSkuId = line.ProductSkuId,
                    ProductSkuCode = sku?.SkuCode,
                    ProductName = productName,
                    UomId = line.UomId,
                    UomCode = uom?.Code,
                    OrderedQuantity = line.Quantity,
                    AvailableStock = currentStock,
                    MaxDeliverable = maxDeliverable,
                    IsFullyAvailable = isFullyAvailable,
                    ProductionBatchId = productionBatches.FirstOrDefault()?.Id,
                    HasPendingDelivery = pendingDeliveries > 0
                });
            }

            // เฉพาะ Sales Orders ที่มีของพร้อมส่งอย่างน้อย 1 รายการ
            var hasReadyItems = readyToShipLines.Any(line => line.MaxDeliverable > 0);
            if (hasReadyItems)
            {
                var customerName = so.Customer?.Name?.Th ?? so.Customer?.Name?.En ?? "";

                readyToShipOrders.Add(new ReadyToShipOrderDto
                {
                    SalesOrderId = so.Id,
                    CustomerId = so.CustomerId,
                    CustomerName = customerName,
                    OrderDate = so.OrderDate,
                    Status = so.Status,
                    Lines = readyToShipLines.Where(line => line.MaxDeliverable > 0).ToList()
                });
            }
        }

        return new ReadyToShipResponseDto
        {
            Date = startUtc,
            SalesOrders = readyToShipOrders
        };
    }

    /// <summary>
    /// ✅ Confirm Ready to Ship และสร้าง Delivery Orders
    /// </summary>
    public async Task<ConfirmReadyToShipResponseDto> ConfirmReadyToShipAsync(
        ConfirmReadyToShipRequestDto request,
        string currentUserId)
    {
        if (request.SalesOrders == null || request.SalesOrders.Count == 0)
        {
            throw new ArgumentException("กรุณาระบุ Sales Orders ที่ต้องการส่ง");
        }

        var nowUtc = DateTime.UtcNow;
        var deliveryOrderIds = new List<string>();

        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            foreach (var soRequest in request.SalesOrders)
            {
                // หา Customer Branch ID จาก Sales Order หลัก
                var firstLine = soRequest.Lines.FirstOrDefault();
                var customerBranchId = "";

                if (firstLine != null)
                {
                    var salesOrderLine = await _db.SalesOrderLines
                        .FirstOrDefaultAsync(sol => sol.Id == firstLine.SalesOrderLineId);

                    if (salesOrderLine != null)
                    {
                        // ลองใช้ CustomerBranchId จาก Sales Order Line ก่อน
                        if (!string.IsNullOrWhiteSpace(salesOrderLine.CustomerBranchId))
                        {
                            customerBranchId = salesOrderLine.CustomerBranchId;
                        }
                        else
                        {
                            // หา Sales Order เพื่อดึง CustomerId แล้วค้นหา CustomerBranch
                            var salesOrder = await _db.SalesOrders
                                .FirstOrDefaultAsync(so => so.Id == salesOrderLine.OrderId);

                            if (salesOrder != null)
                            {
                                // หา CustomerBranch ที่ active สำหรับ CustomerId นี้
                                var customerBranch = await _db.CustomerBranches
                                    .FirstOrDefaultAsync(cb => cb.CustomerId == salesOrder.CustomerId &&
                                                               cb.Active &&
                                                               cb.DeletedAt == null);

                                if (customerBranch != null)
                                {
                                    customerBranchId = customerBranch.Id;
                                }
                            }
                        }
                    }
                }

                // ถ้ายังไม่ได้ customerBranchId ให้แจ้งข้อผิดพลาด
                if (string.IsNullOrWhiteSpace(customerBranchId))
                {
                    throw new InvalidOperationException(
                        $"ไม่พบ Customer Branch ที่ active สำหรับ Sales Order: {soRequest.SalesOrderId}");
                }

                // สร้าง Delivery Order
                var deliveryOrder = new Models.DeliveryOrder
                {
                    //Id = $"DO-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
                    DeliveryDate = nowUtc,
                    CustomerBranchId = customerBranchId,
                    Status = "DELIVERED",
                    CreatedAt = nowUtc,
                    CreatedBy = currentUserId,
                    UpdatedAt = nowUtc,
                    UpdatedBy = currentUserId
                };

                _db.DeliveryOrders.Add(deliveryOrder);
                deliveryOrderIds.Add(deliveryOrder.Id);

                // สร้าง Delivery Order Lines
                foreach (var lineRequest in soRequest.Lines)
                {
                    var salesOrderLine = await _db.SalesOrderLines
                        .FirstOrDefaultAsync(sol => sol.Id == lineRequest.SalesOrderLineId);

                    if (salesOrderLine == null) continue;

                    // หา Production Batch ที่เกี่ยวข้อง (ถ้ามี)
                    var productionBatch = await _db.ProductionBatches
                        .Include(pb => pb.ProductionOrder)
                        .Where(pb => pb.ProductionOrder.ProductSkuId == salesOrderLine.ProductSkuId &&
                                     pb.Status == "COMPLETED")
                        .FirstOrDefaultAsync();

                    var deliveryLine = new DeliveryOrderLine
                    {
                        //Id = Guid.NewGuid().ToString(),
                        DeliveryOrderId = deliveryOrder.Id,
                        ProductSkuId = salesOrderLine.ProductSkuId,
                        OrderedQuantity = lineRequest.DeliveryQuantity,
                        DeliveredQuantity = 0, // ยังไม่ได้ส่ง
                        UomId = salesOrderLine.UomId,
                        ProductionBatchId = productionBatch?.Id, // ✅ เพิ่ม production_batch_id
                        CreatedAt = nowUtc,
                        CreatedBy = currentUserId
                    };

                    _db.DeliveryOrderLines.Add(deliveryLine);

                    // ✅ ตัด Stock และสร้าง Stock Move
                    var stockLots = await _db.StockLots
                        .Where(sl => sl.ProductSkuId == salesOrderLine.ProductSkuId
                                     && sl.Status == "AVAILABLE"
                                     && sl.Quantity > 0)
                        .OrderBy(sl => sl.ReceivedDate) // FIFO
                        .ToListAsync();

                    var remainingQty = lineRequest.DeliveryQuantity;
                    foreach (var lot in stockLots)
                    {
                        if (remainingQty <= 0) break;

                        var qtyToDeduct = Math.Min(lot.Quantity, remainingQty);

                        // ตัด stock lot
                        lot.Quantity -= qtyToDeduct;
                        if (lot.Quantity == 0)
                        {
                            lot.Status = "CONSUMED";
                        }

                        lot.UpdatedAt = nowUtc;
                        lot.UpdatedBy = currentUserId;

                        // สร้าง stock move (OUT)
                        var stockMove = new PCF.API.Models.StockMove
                        {
                            //Id = Guid.NewGuid().ToString(),
                            StockLotId = lot.Id,
                            ProductSkuId = salesOrderLine.ProductSkuId,
                            UomId = salesOrderLine.UomId,
                            Quantity = -qtyToDeduct, // ติดลบเพราะเป็น OUT
                            FromWarehouseId = lot.WarehouseId,
                            ToWarehouseId = null,
                            MoveTypeId = "DELIVERY_OUT",
                            ReferenceType = "DELIVERY_ORDER",
                            ReferenceId = deliveryOrder.Id,
                            MoveDate = nowUtc,
                            CreatedAt = nowUtc,
                            CreatedBy = currentUserId,
                            UpdatedAt = nowUtc,
                            UpdatedBy = currentUserId
                        };

                        _db.StockMoves.Add(stockMove);
                        remainingQty -= qtyToDeduct;
                    }

                    if (remainingQty > 0)
                    {
                        throw new InvalidOperationException(
                            $"ไม่มี stock เพียงพอสำหรับ {salesOrderLine.ProductSkuId} (ขาด {remainingQty})");
                    }
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new ConfirmReadyToShipResponseDto
            {
                Message = "สร้าง Delivery Orders สำเร็จ",
                SalesOrdersProcessed = request.SalesOrders.Count,
                DeliveryOrdersCreated = deliveryOrderIds.Count,
                DeliveryOrderIds = deliveryOrderIds
            };
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// ✅ Confirm Purchase Orders และสร้าง Goods Receipts
    /// </summary>
public async Task<ConfirmPurchaseOrdersResponseDto> ConfirmPurchaseOrdersAsync(
    ConfirmPurchaseOrdersRequestDto request,
    string? currentUserId)
{
    if (request.PurchaseOrders == null || request.PurchaseOrders.Count == 0)
        throw new ArgumentException("กรุณาระบุ Purchase Orders อย่างน้อย 1 รายการ");

    var nowUtc = DateTime.UtcNow;
    // ปรับเวลาปัจจุบันเป็นเวลาไทย (UTC+7) เพื่อหาค่า "วันนี้" ของไทย
    var todayThai = nowUtc.AddHours(7).Date; 
    
    var touchedPos = new List<PurchaseOrder>();

    await using var tx = await _db.Database.BeginTransactionAsync();
    try
    {
        foreach (var poItem in request.PurchaseOrders)
        {
            if (poItem == null) continue;

            // 1) หา context ของ PO เดิม (ถ้ามี)
            PurchaseOrder? poFromId = null;
            if (!string.IsNullOrWhiteSpace(poItem.PurchaseOrderId))
            {
                var poIds = poItem.PurchaseOrderId.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(id => id.Trim())
                    .ToArray();

                if (poIds.Length > 0)
                {
                    poFromId = await _db.PurchaseOrders
                        .Include(p => p.PurchaseOrderLines)
                        .Where(p => poIds.Contains(p.Id))
                        .FirstOrDefaultAsync();

                    // อัปเดตใบอื่นๆ ในกลุ่ม (กรณีรวมหลาย Draft) ให้เป็น CONFIRMED ด้วย
                    if (poIds.Length > 1)
                    {
                        var otherPos = await _db.PurchaseOrders
                            .Where(p => poIds.Contains(p.Id) && p.Id != poFromId.Id && p.Status == "DRAFT")
                            .ToListAsync();
                        foreach (var otherPo in otherPos)
                        {
                            otherPo.Status = "CONFIRMED";
                            otherPo.UpdatedAt = nowUtc;
                            otherPo.UpdatedBy = currentUserId;
                        }
                    }
                }
            }

            // 2) ✅ คำนวณวันที่บันทึก (OrderDate) ให้ตรงกับวันที่ตั้งใจ
            // ใช้จาก Request ก่อน -> ถ้าไม่มีใช้จาก PO เดิม -> ถ้าไม่มีใช้ "วันนี้" (เวลาไทย)
            DateTime finalOrderDate;
            if (poItem.OrderDate.HasValue)
            {
                // ✅ FIX: Convert to Thai time first to ensure we get the correct "Day" in Thailand
                // e.g. 2026-01-22 17:00:00 UTC (Thai 00:00) -> AddHours(7) -> 2026-01-23 00:00 -> Date = 23rd
                var thaiTime = poItem.OrderDate.Value.ToUniversalTime().AddHours(7);
                finalOrderDate = DateTime.SpecifyKind(thaiTime.Date, DateTimeKind.Utc);
            }
            else if (poFromId != null)
            {
                // ถ้าเป็นใบเดิม ให้ขยับมาเป็นวันที่กด Confirm (Today Thai) 
                finalOrderDate = DateTime.SpecifyKind(todayThai, DateTimeKind.Utc);
            }
            else
            {
                finalOrderDate = DateTime.SpecifyKind(todayThai, DateTimeKind.Utc);
            }

            // 3) ✅ Map Expected Delivery Date
            DateTime? expectedDeliveryDate = poItem.ExpectedDeliveryDate?.ToUniversalTime();

            var supplierId = !string.IsNullOrWhiteSpace(poItem.SupplierId) ? poItem.SupplierId.Trim() : poFromId?.SupplierId;
            var warehouseId = !string.IsNullOrWhiteSpace(poItem.WarehouseId) ? poItem.WarehouseId.Trim() : poFromId?.WarehouseId;

            var salesOrderIdsNote = (poItem.SalesOrderIds != null && poItem.SalesOrderIds.Count > 0)
                ? $"Created from SalesOrderIds: {string.Join(",", poItem.SalesOrderIds)}"
                : null;

            PurchaseOrder targetPo;

            if (poFromId != null)
            {
                // ✅ UPDATE: อัปเดตใบเดิมที่มีอยู่
                targetPo = poFromId;
                targetPo.Status = "CONFIRMED";
                targetPo.OrderDate = finalOrderDate; // บังคับอัปเดตวันที่ให้เป็นวันที่กด Confirm
                targetPo.ExpectedDeliveryDate = expectedDeliveryDate ?? targetPo.ExpectedDeliveryDate; // ✅ Update Expected Date
                targetPo.UpdatedAt = nowUtc;
                targetPo.UpdatedBy = currentUserId;

                if (!string.IsNullOrEmpty(salesOrderIdsNote))
                {
                    targetPo.Notes = string.IsNullOrEmpty(targetPo.Notes) 
                        ? salesOrderIdsNote 
                        : $"{targetPo.Notes}; {salesOrderIdsNote}";
                }
            }
            else
            {
                // ✅ INSERT: สร้างใบใหม่
                targetPo = new PurchaseOrder
                {
                    SupplierId = supplierId,
                    WarehouseId = warehouseId,
                    OrderDate = finalOrderDate,
                    ExpectedDeliveryDate = expectedDeliveryDate, // ✅ Set Expected Date
                    Status = "CONFIRMED",
                    Notes = salesOrderIdsNote,
                    CreatedAt = nowUtc,
                    CreatedBy = currentUserId,
                    UpdatedAt = nowUtc,
                    UpdatedBy = currentUserId
                };
                _db.PurchaseOrders.Add(targetPo);
            }
            touchedPos.Add(targetPo);

            // 3) จัดการรายการสินค้า (Lines) เฉพาะกรณีสร้าง PO ใหม่
            if (poFromId == null)
            {
                var mergedLines = (poItem.Lines ?? new List<PurchaseOrderLineConfirmDto>())
                    .Where(x => x != null && !string.IsNullOrWhiteSpace(x.ProductSkuId))
                    .GroupBy(x => new { ProductSkuId = x.ProductSkuId.Trim(), UomId = (x.UomId ?? "").Trim() })
                    .Select(g => new
                    {
                        g.Key.ProductSkuId,
                        MustProduce = g.Sum(x => x.MustProduce),
                        UomId = string.IsNullOrWhiteSpace(g.Key.UomId) ? null : g.Key.UomId,
                        OrderedQuantity = g.Sum(x => x.OrderedQuantity)
                    });

                foreach (var line in mergedLines)
                {
                    string? uomId = line.UomId;
                    if (string.IsNullOrWhiteSpace(uomId))
                    {
                        uomId = await _db.ProductSkus.AsNoTracking()
                            .Where(s => s.Id == line.ProductSkuId)
                            .Select(s => s.UomId).FirstOrDefaultAsync();
                    }

                    decimal? unitCost = await _db.SupplierProducts.AsNoTracking()
                        .Where(x => x.SupplierId == supplierId && x.ProductSkuId == line.ProductSkuId)
                        .Select(x => (decimal?)x.UnitPrice).FirstOrDefaultAsync();

                    _db.PurchaseOrderLines.Add(new PurchaseOrderLine
                    {
                        PurchaseOrder = targetPo,
                        ProductSkuId = line.ProductSkuId,
                        Quantity = line.OrderedQuantity,
                        MustProduce = line.MustProduce,
                        UomId = uomId,
                        UnitCost = unitCost,
                        CreatedAt = nowUtc,
                        CreatedBy = currentUserId,
                        UpdatedAt = nowUtc,
                        UpdatedBy = currentUserId
                    });
                }
            }
        }

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return new ConfirmPurchaseOrdersResponseDto
        {
            PurchaseOrdersConfirmed = touchedPos.Count,
            Message = $"ยืนยันสำเร็จ {touchedPos.Count} รายการ"
        };
    }
    catch (Exception)
    {
        await tx.RollbackAsync();
        throw;
    }
}

    public async Task<byte[]> ExportSupplierPurchaseOrdersZipByDateAsync(DateOnly date)
    {
        // ใช้ range filter กัน timezone (เหมือน GetByDateAsync)
        var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);

        // ✅ ดึงข้อมูลจาก purchase_orders + purchase_order_lines เท่านั้น (ตาม requirement)
        var rows = await (
            from po in _db.PurchaseOrders.AsNoTracking()
            join pol in _db.PurchaseOrderLines.AsNoTracking()
                on po.Id equals pol.PurchaseOrderId
            join sup in _db.Suppliers.AsNoTracking()
                on po.SupplierId equals sup.Id
            join sku in _db.ProductSkus.AsNoTracking()
                on pol.ProductSkuId equals sku.Id
            join uom in _db.UOMs.AsNoTracking()
                on pol.UomId equals uom.Id into uomLeft
            from uom in uomLeft.DefaultIfEmpty()
            where po.OrderDate >= startUtc && po.OrderDate < endUtc
            select new
            {
                SupplierId = sup.Id,
                SupplierCode = sup.Code,
                SupplierName = sup.Name, // MultiLangString
                ProductSkuId = sku.Id,
                ProductName = sku.Name, // MultiLangString
                pol.UomId,
                UomName = uom != null ? uom.Name : null,
                pol.Quantity
            }
        ).ToListAsync();

        // ถ้าไม่มีข้อมูล -> export zip เปล่า (หรือจะ throw 404 ก็ได้)
        if (rows.Count == 0)
        {
            using var emptyMs = new MemoryStream();
            using (var zip = new ZipArchive(emptyMs, ZipArchiveMode.Create, leaveOpen: true))
            {
                // ใส่ไฟล์ readme สั้น ๆ ให้รู้ว่าไม่มีข้อมูล (optional)
                var entry = zip.CreateEntry("README.txt");
                await using var es = entry.Open();
                await using var sw = new StreamWriter(es);
                await sw.WriteAsync("No purchase_orders found for selected date.");
            }

            return emptyMs.ToArray();
        }

        // ✅ group by supplier แล้วรวมสินค้า (product+uom) เป็นยอดรวมต่อ supplier
        var supplierGroups = rows
            .GroupBy(x => new { x.SupplierId, x.SupplierCode })
            .Select(g => new
            {
                g.Key.SupplierId,
                g.Key.SupplierCode,
                SupplierNameTh = GetMultiLangText(g.First().SupplierName, preferTh: true),
                Items = g.GroupBy(x => new { x.ProductSkuId, x.UomId })
                    .Select(gg => new
                    {
                        ProductNameTh = GetMultiLangText(gg.First().ProductName, preferTh: true),
                        UomNameTh = gg.First().UomName != null
                            ? GetMultiLangText(gg.First().UomName!, preferTh: true)
                            : "",
                        Quantity = gg.Sum(r => r.Quantity)
                    })
                    .OrderBy(x => x.ProductNameTh)
                    .ToList()
            })
            .OrderBy(x => x.SupplierNameTh)
            .ToList();

        // ✅ สร้าง zip
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var sup in supplierGroups)
            {
                // สร้าง xlsx ตามรูปแนบ
                var xlsxBytes = BuildSupplierXlsxLikeTemplate(
                    date,
                    sup.SupplierNameTh, // ✅ ส่งชื่อ supplier (ดึงจากตาราง suppliers ผ่าน sup.Name)
                    sup.Items.Select(i => new ExportRow
                    {
                        Name = string.IsNullOrWhiteSpace(i.UomNameTh)
                            ? i.ProductNameTh
                            : $"{i.ProductNameTh} ({i.UomNameTh})",
                        Quantity = i.Quantity
                    }).ToList()
                );

                var safeSupplier = SanitizeFileName(string.IsNullOrWhiteSpace(sup.SupplierNameTh)
                    ? sup.SupplierCode
                    : sup.SupplierNameTh);
                var entryName = $"{date:yyyy-MM-dd}_{safeSupplier}.xlsx";

                var entry = zip.CreateEntry(entryName, CompressionLevel.Fastest);
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(xlsxBytes, 0, xlsxBytes.Length);
            }
        }
    
        return ms.ToArray();
    }

    // ===== helpers =====

    private sealed class ExportRow
    {
        public string Name { get; set; } = "";
        public decimal Quantity { get; set; }
        // ✅ NEW Fields
        public decimal UnitPrice { get; set; }
        public decimal Amount { get; set; }
    }

    private static byte[] BuildSupplierXlsxLikeTemplate(DateOnly date, string supplierName, List<ExportRow> rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("PO");

        // ===== Header (เหมือนรูปแนบ) =====
        ws.Cell(1, 1).Value = ToThaiDateText(date);
        ws.Cell(1, 2).Value = "ยอดสั่งซื้อจริง";

        // ✅ ตรงนี้เปลี่ยนจากข้อความ "supplierName" -> ชื่อ supplier จริงจากตาราง
        ws.Cell(2, 1).Value = string.IsNullOrWhiteSpace(supplierName) ? "-" : supplierName;
        ws.Cell(2, 2).Value = "";

        // สีเหมือนรูป: เหลืองซ้าย, เขียวขวา
        var yellow = XLColor.FromHtml("#FFEB3B");
        var green = XLColor.FromHtml("#8BC34A");

        ws.Range(1, 1, 2, 1).Style.Fill.BackgroundColor = yellow;
        ws.Range(1, 2, 2, 2).Style.Fill.BackgroundColor = green;

        ws.Range(1, 1, 2, 2).Style
            .Font.SetBold()
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

        ws.Row(1).Height = 22;
        ws.Row(2).Height = 22;

        // ===== Data rows =====
        int r = 3;
        foreach (var it in rows)
        {
            ws.Cell(r, 1).Value = it.Name ?? "";
            ws.Cell(r, 2).Value = it.Quantity;
            ws.Cell(r, 2).Style.NumberFormat.Format = "0.00";
            r++;
        }

        // ===== Column widths =====
        ws.Column(1).Width = 40;
        ws.Column(2).Width = 18;

        // ===== Alignments =====
        var lastRow = Math.Max(2, r - 1);
        if (lastRow >= 3)
        {
            ws.Range(3, 1, lastRow, 1).Style.Alignment
                .SetHorizontal(XLAlignmentHorizontalValues.Left);

            ws.Range(3, 2, lastRow, 2).Style.Alignment
                .SetHorizontal(XLAlignmentHorizontalValues.Right);
        }

        // ===== Borders (compat มาก ๆ: วาดขอบทีละเซลล์) =====
        var range = ws.Range(1, 1, lastRow, 2);
        foreach (var cell in range.Cells())
        {
            var b = cell.Style.Border;
            b.TopBorder = XLBorderStyleValues.Thin;
            b.BottomBorder = XLBorderStyleValues.Thin;
            b.LeftBorder = XLBorderStyleValues.Thin;
            b.RightBorder = XLBorderStyleValues.Thin;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name.Trim();
    }

    // แปลง DateOnly -> "25 ธันวาคม 2568"
    private static string ToThaiDateText(DateOnly d)
    {
        string[] months = new[]
        {
            "มกราคม", "กุมภาพันธ์", "มีนาคม", "เมษายน", "พฤษภาคม", "มิถุนายน",
            "กรกฎาคม", "สิงหาคม", "กันยายน", "ตุลาคม", "พฤศจิกายน", "ธันวาคม"
        };
        var buddhistYear = d.Year + 543;
        var monthName = months[d.Month - 1];
        return $"{d.Day} {monthName} {buddhistYear}";
    }

    // MultiLangString: prefer th ถ้ามี
    private static string GetMultiLangText(MultiLangString? m, bool preferTh)
    {
        if (m == null) return "";
        if (preferTh && !string.IsNullOrWhiteSpace(m.Th)) return m.Th;
        if (!string.IsNullOrWhiteSpace(m.En)) return m.En;
        if (!string.IsNullOrWhiteSpace(m.Th)) return m.Th;
        return "";
    }

    // ============================================
    // CRUD Operations
    // ============================================

    public async Task<PurchaseOrderListResponseDto> GetListAsync(
        int page, int limit, string? keyword, string? status,
        DateOnly? fromDate, DateOnly? toDate, string? supplierId, string? warehouseId)
    {
        var query = _db.PurchaseOrders
            .Include(po => po.Supplier)
            .Include(po => po.Warehouse)
            .Include(po => po.PurchaseOrderLines)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(po => po.Id.Contains(keyword) ||
                                      (po.Supplier != null && po.Supplier.Code != null &&
                                       po.Supplier.Code.Contains(keyword)));
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(po => po.Status == status);
        }

        if (fromDate.HasValue)
        {
            var from = DateTime.SpecifyKind(fromDate.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(po => po.OrderDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = DateTime.SpecifyKind(toDate.Value.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc);
            query = query.Where(po => po.OrderDate <= to);
        }

        if (!string.IsNullOrEmpty(supplierId))
        {
            query = query.Where(po => po.SupplierId == supplierId);
        }

        if (!string.IsNullOrEmpty(warehouseId))
        {
            query = query.Where(po => po.WarehouseId == warehouseId);
        }

        var totalItems = await query.CountAsync();
        var totalPages = (int)Math.Ceiling((double)totalItems / limit);

        var items = await query
            .OrderByDescending(po => po.OrderDate)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(po => new PurchaseOrderListItemDto
            {
                Id = po.Id,
                SupplierId = po.SupplierId,
                SupplierName = po.Supplier != null ? GetMultiLangText(po.Supplier.Name, true) : null,
                WarehouseId = po.WarehouseId,
                WarehouseName = po.Warehouse != null ? GetMultiLangText(po.Warehouse.Name, true) : null,
                OrderDate = po.OrderDate,
                ExpectedDeliveryDate = po.ExpectedDeliveryDate,
                Status = po.Status,
                TotalAmount = po.TotalAmount,
                LineCount = po.PurchaseOrderLines.Count,
                TotalOrderedQty = po.PurchaseOrderLines.Sum(l => l.Quantity),
                TotalReceivedQty = 0 // TODO: Calculate from goods receipts
            })
            .ToListAsync();

        return new PurchaseOrderListResponseDto
        {
            Items = items,
            Page = page,
            Limit = limit,
            TotalItems = totalItems,
            TotalPages = totalPages
        };
    }

    public async Task<PurchaseOrderDetailDto?> GetByIdAsync(string id)
    {
        var po = await _db.PurchaseOrders
            .Include(p => p.Supplier)
            .Include(p => p.Warehouse)
            .Include(p => p.PurchaseOrderLines)
            .ThenInclude(l => l.ProductSku)
            .Include(p => p.PurchaseOrderLines)
            .ThenInclude(l => l.Uom)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (po == null)
            return null;

        return new PurchaseOrderDetailDto
        {
            Id = po.Id,
            SupplierId = po.SupplierId,
            SupplierName = po.Supplier != null ? GetMultiLangText(po.Supplier.Name, true) : null,
            WarehouseId = po.WarehouseId,
            WarehouseName = po.Warehouse != null ? GetMultiLangText(po.Warehouse.Name, true) : null,
            OrderDate = po.OrderDate,
            ExpectedDeliveryDate = po.ExpectedDeliveryDate,
            OrderType = po.OrderType ?? "RAW_MATERIAL",
            Status = po.Status,
            TotalAmount = po.TotalAmount,
            PaymentTerms = po.PaymentTerms,
            Notes = po.Notes,
            Lines = po.PurchaseOrderLines.Select(l => new PurchaseOrderLineDetailDto
            {
                Id = l.Id,
                ProductSkuId = l.ProductSkuId,
                SkuCode = l.ProductSku?.SkuCode,
                ProductName = l.ProductSku != null ? GetMultiLangText(l.ProductSku.Name, true) : null,
                Quantity = l.Quantity,
                UomId = l.UomId,
                UomCode = l.Uom?.Code,
                UnitCost = l.UnitCost,
                DiscountPercent = l.DiscountPercent,
                DiscountAmount = l.DiscountAmount,
                LineCost = l.LineCost,
                Notes = l.Notes
            }).ToList()
        };
    }

    public async Task<PurchaseOrderDetailDto> CreateAsync(CreatePurchaseOrderDto dto, string? currentUserId)
    {
        var nowUtc = DateTime.UtcNow;

        var po = new PurchaseOrder
        {
            // Id will be auto-generated by database trigger
            SupplierId = dto.SupplierId,
            WarehouseId = dto.WarehouseId,
            OrderDate = dto.OrderDate.ToUniversalTime(),
            ExpectedDeliveryDate = dto.ExpectedDeliveryDate?.ToUniversalTime(),
            OrderType = dto.OrderType ?? "RAW_MATERIAL",
            Status = "DRAFT",
            PaymentTerms = dto.PaymentTerms,
            Notes = dto.Notes,
            TotalAmount = 0,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        _db.PurchaseOrders.Add(po);
        await _db.SaveChangesAsync(); // Save to get PO ID from database

        // Add lines
        decimal totalAmount = 0;
        foreach (var lineDto in dto.Lines)
        {
            var lineCost = lineDto.Quantity * lineDto.UnitCost;
            if (lineDto.DiscountPercent.HasValue)
                lineCost -= lineCost * (lineDto.DiscountPercent.Value / 100);
            if (lineDto.DiscountAmount.HasValue)
                lineCost -= lineDto.DiscountAmount.Value;

            var line = new PurchaseOrderLine
            {
                PurchaseOrderId = po.Id,
                ProductSkuId = lineDto.ProductSkuId,
                Quantity = lineDto.Quantity,
                UomId = lineDto.UomId,
                UnitCost = lineDto.UnitCost,
                DiscountPercent = lineDto.DiscountPercent,
                DiscountAmount = lineDto.DiscountAmount,
                LineCost = lineCost,
                Notes = lineDto.Notes,
                CreatedAt = nowUtc
            };
            _db.PurchaseOrderLines.Add(line);
            totalAmount += lineCost;
        }

        po.TotalAmount = totalAmount;
        await _db.SaveChangesAsync();

        return (await GetByIdAsync(po.Id))!;
    }

    public async Task<PurchaseOrderDetailDto> UpdateAsync(string id, UpdatePurchaseOrderDto dto, string? currentUserId)
    {
        var po = await _db.PurchaseOrders
            .Include(p => p.PurchaseOrderLines)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (po == null)
            throw new InvalidOperationException($"Purchase Order {id} not found");

        var nowUtc = DateTime.UtcNow;

        // Update PO fields
        if (dto.ExpectedDeliveryDate.HasValue)
            po.ExpectedDeliveryDate = dto.ExpectedDeliveryDate.Value.ToUniversalTime();
        if (!string.IsNullOrEmpty(dto.OrderType))
            po.OrderType = dto.OrderType;
        if (!string.IsNullOrEmpty(dto.PaymentTerms))
            po.PaymentTerms = dto.PaymentTerms;
        if (!string.IsNullOrEmpty(dto.Notes))
            po.Notes = dto.Notes;
        if (!string.IsNullOrEmpty(dto.Status))
            po.Status = dto.Status;
        po.UpdatedAt = nowUtc;

        // Update lines if provided
        if (dto.Lines != null)
        {
            decimal totalAmount = 0;
            var existingLineIds = po.PurchaseOrderLines.Select(l => l.Id).ToHashSet();

            foreach (var lineDto in dto.Lines)
            {
                if (lineDto.IsDeleted && !string.IsNullOrEmpty(lineDto.Id))
                {
                    // Delete line
                    var lineToDelete = po.PurchaseOrderLines.FirstOrDefault(l => l.Id == lineDto.Id);
                    if (lineToDelete != null)
                    {
                        _db.PurchaseOrderLines.Remove(lineToDelete);
                    }
                }
                else if (!string.IsNullOrEmpty(lineDto.Id) && existingLineIds.Contains(lineDto.Id))
                {
                    // Update existing line
                    var existingLine = po.PurchaseOrderLines.First(l => l.Id == lineDto.Id);
                    existingLine.ProductSkuId = lineDto.ProductSkuId;
                    existingLine.Quantity = lineDto.Quantity;
                    existingLine.UomId = lineDto.UomId;
                    existingLine.UnitCost = lineDto.UnitCost;
                    existingLine.DiscountPercent = lineDto.DiscountPercent;
                    existingLine.DiscountAmount = lineDto.DiscountAmount;
                    existingLine.Notes = lineDto.Notes;

                    var lineCost = lineDto.Quantity * lineDto.UnitCost;
                    if (lineDto.DiscountPercent.HasValue)
                        lineCost -= lineCost * (lineDto.DiscountPercent.Value / 100);
                    if (lineDto.DiscountAmount.HasValue)
                        lineCost -= lineDto.DiscountAmount.Value;
                    existingLine.LineCost = lineCost;
                    totalAmount += lineCost;
                }
                else
                {
                    // Add new line
                    var lineCost = lineDto.Quantity * lineDto.UnitCost;
                    if (lineDto.DiscountPercent.HasValue)
                        lineCost -= lineCost * (lineDto.DiscountPercent.Value / 100);
                    if (lineDto.DiscountAmount.HasValue)
                        lineCost -= lineDto.DiscountAmount.Value;

                    var newLine = new PurchaseOrderLine
                    {
                        PurchaseOrderId = po.Id,
                        ProductSkuId = lineDto.ProductSkuId,
                        Quantity = lineDto.Quantity,
                        UomId = lineDto.UomId,
                        UnitCost = lineDto.UnitCost,
                        DiscountPercent = lineDto.DiscountPercent,
                        DiscountAmount = lineDto.DiscountAmount,
                        LineCost = lineCost,
                        Notes = lineDto.Notes,
                        CreatedAt = nowUtc
                    };
                    _db.PurchaseOrderLines.Add(newLine);
                    totalAmount += lineCost;
                }
            }

            po.TotalAmount = totalAmount;
        }

        await _db.SaveChangesAsync();
        return (await GetByIdAsync(id))!;
    }

    public async Task DeleteAsync(string id)
    {
        var po = await _db.PurchaseOrders
            .Include(p => p.PurchaseOrderLines)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (po == null)
            throw new InvalidOperationException($"Purchase Order {id} not found");

        // Only allow deletion of DRAFT orders
        if (po.Status != "DRAFT" && po.Status != "CANCELLED")
        {
            throw new InvalidOperationException(
                $"Cannot delete Purchase Order with status {po.Status}. Only DRAFT or CANCELLED orders can be deleted.");
        }

        _db.PurchaseOrderLines.RemoveRange(po.PurchaseOrderLines);
        _db.PurchaseOrders.Remove(po);
        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// ยกเลิก PO (เปลี่ยน Status จาก CONFIRMED เป็น CANCELLED)
    /// </summary>
    public async Task CancelAsync(string id, string? currentUserId)
    {
        var po = await _db.PurchaseOrders
            .FirstOrDefaultAsync(p => p.Id == id);

        if (po == null)
            throw new InvalidOperationException($"Purchase Order {id} not found");

        // Allow cancellation of CONFIRMED, PRINTED, or DRAFT orders
        if (po.Status != "CONFIRMED" && po.Status != "DRAFT" && po.Status != "PRINTED")
        {
            throw new InvalidOperationException(
                $"Cannot cancel Purchase Order with status {po.Status}. Only CONFIRMED, PRINTED, or DRAFT orders can be cancelled.");
        }

        po.Status = "CANCELLED";
        po.UpdatedAt = DateTime.UtcNow;
        po.UpdatedBy = currentUserId;

        await _db.SaveChangesAsync();
        Console.WriteLine($"[PO-CANCEL] PO {id} cancelled by {currentUserId}");
    }

    /// <summary>
    /// ✅ NEW: ปิด PO (Supplier ส่งของไม่ครบ และไม่ส่งอีกแล้ว)
    /// เปลี่ยน Status เป็น CLOSED เพื่อไม่ให้ระบบนับเป็น PendingPO อีก
    /// </summary>
    public async Task ClosePurchaseOrderAsync(string id, string? currentUserId)
    {
        var po = await _db.PurchaseOrders
            .FirstOrDefaultAsync(p => p.Id == id);

        if (po == null)
            throw new InvalidOperationException($"Purchase Order {id} not found");

        // Only allow closing CONFIRMED or PRINTED orders
        if (po.Status != "CONFIRMED" && po.Status != "PRINTED")
        {
            throw new InvalidOperationException(
                $"Cannot close Purchase Order with status {po.Status}. Only CONFIRMED or PRINTED orders can be closed.");
        }

        po.Status = "CLOSED";
        po.UpdatedAt = DateTime.UtcNow;
        po.UpdatedBy = currentUserId;

        await _db.SaveChangesAsync();
        Console.WriteLine($"[PO-CLOSE] PO {id} closed by {currentUserId} (supplier won't deliver remaining qty)");
    }

    /// <summary>
    /// Fallback weight conversion when ProductSkuUom configs are not available

    /// Supports: kg, g, mg conversions
    /// </summary>
    private static decimal? TryStandardWeightConversion(string fromUomId, string toUomId, decimal quantity)
    {
        // Define standard weight UOM codes and their ratio to grams
        var weightUomRatios = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            { "UOM-00001", 1000m }, // kg (from database)
            { "UOM-00006", 1000m }, // kg = 1000g
            { "UOM-00008", 1m }, // gram = 1g
            { "kg", 1000m },
            { "kilogram", 1000m },
            { "g", 1m },
            { "gram", 1m },
            { "mg", 0.001m },
            { "milligram", 0.001m }
        };

        // Try to find conversion factors
        if (!weightUomRatios.TryGetValue(fromUomId, out var fromRatio))
            return null;
        if (!weightUomRatios.TryGetValue(toUomId, out var toRatio))
            return null;

        // Convert: fromUnit -> grams -> toUnit
        var inGrams = quantity * fromRatio;
        var result = inGrams / toRatio;

        return result;
    }

    /// <summary>
    /// Check if UOM is weight-based (kg, gram, mg)
    /// </summary>
    private static bool IsWeightBasedUom(string? uomId)
    {
        if (string.IsNullOrEmpty(uomId)) return false;

        var weightUoms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UOM-00001", // kg (from database)
            "UOM-00006", // kg
            "UOM-00008", // gram
            "kg", "kilogram", "g", "gram", "mg", "milligram"
        };

        return weightUoms.Contains(uomId);
    }

    public async Task<PurchaseOrderSuggestionsResponseDto> GetPurchaseOrderByDateAsync(DateOnly date, string status = "CONFIRMED")
    {
        var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);
        // ✅ FIX: Include timezone-shifted POs (e.g., UTC+7 where 17:00 UTC on Jan 15 = midnight Jan 16 in Thailand)
        var thaiOffsetUtc = startUtc.AddHours(-7); // Account for UTC+7 timezone

      var data = await _db.PurchaseOrders
        .Include(po => po.Supplier)
        .Include(po => po.PurchaseOrderLines)
        .ThenInclude(pol => pol.ProductSku)
        .Include(po => po.PurchaseOrderLines)
        .ThenInclude(pol => pol.Uom)
    // แก้ไข: ใช้ .ToUpper() ทั้งคู่เพื่อให้รองรับทุกรูปแบบตัวอักษร
        .Where(po => po.OrderDate >= thaiOffsetUtc && po.OrderDate < endUtc 
        && (po.Status.ToUpper() == status.ToUpper() || (status.ToUpper() == "CONFIRMED" && po.Status.ToUpper() == "PRINTED")))        .OrderBy(po => po.CreatedAt)
        .AsNoTracking()
        .ToListAsync();

        var allSkuIds = data.SelectMany(po => po.PurchaseOrderLines).Select(pol => pol.ProductSkuId).Distinct().ToList();
        var stockMap = await _db.StockLots
            .Where(lot => allSkuIds.Contains(lot.ProductSkuId))
            .GroupBy(lot => lot.ProductSkuId)
            .Select(g => new { ProductSkuId = g.Key, TotalQuantity = g.Sum(lot => lot.Quantity) })
            .ToDictionaryAsync(x => x.ProductSkuId, x => x.TotalQuantity);

        var suggestions = data.Select(po =>
        {
            var salesOrderIds = new List<string>();
            if (string.IsNullOrWhiteSpace(po.Notes))
                return new PurchaseOrderSuggestionDto
                {
                    PurchaseOrderId = po.Id,
                    SupplierId = po.SupplierId,
                    SupplierName = GetMultiLangText(po.Supplier.Name, true),
                    OrderDate = po.OrderDate,
                    Status = po.Status, // ✅ Map Status

                    SalesOrderIds = salesOrderIds,
                    Lines = po.PurchaseOrderLines.Select(pol => new PurchaseOrderLineSuggestionDto
                    {
                        PurchaseOrderLineId = pol.Id,
                        ProductSkuId = pol.ProductSkuId,
                        ProductSkuCode = pol.ProductSku?.SkuCode,
                        ProductName = pol.ProductSku != null ? GetMultiLangText(pol.ProductSku.Name, true) : null,
                        UomId = pol.UomId ?? "",
                        UomCode = pol.Uom?.Code,
                        UomName = pol.Uom?.Name,
                        RequiredQuantity = pol.Quantity,
                        CurrentStock = stockMap.GetValueOrDefault(pol.ProductSkuId, 0),
                        SuggestedQuantity = pol.Quantity,
                        OrderedQuantity = pol.Quantity,
                        PackCount = pol.MustProduce ?? 0,
                        Calc = new PurchaseOrderSuggestionCalcDto
                        {
                            SalesOrderIds = salesOrderIds
                        }
                    }).ToList()
                };
            var prefix = "Created from SalesOrderIds: ";
            if (po.Notes.Contains(prefix))
            {
                var parts = po.Notes.Split([prefix], StringSplitOptions.None);
                if (parts.Length > 1)
                {
                    salesOrderIds = parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .ToList();
                }
            }

            return new PurchaseOrderSuggestionDto
            {
                PurchaseOrderId = po.Id,
                SupplierId = po.SupplierId,
                SupplierName = GetMultiLangText(po.Supplier.Name, true),
                OrderDate = po.OrderDate,
                Status = po.Status, // ✅ Map Status

                SalesOrderIds = salesOrderIds,
                Lines = po.PurchaseOrderLines.Select(pol => new PurchaseOrderLineSuggestionDto
                {
                    PurchaseOrderLineId = pol.Id,
                    ProductSkuId = pol.ProductSkuId,
                    ProductSkuCode = pol.ProductSku?.SkuCode,
                    ProductName = pol.ProductSku != null ? GetMultiLangText(pol.ProductSku.Name, true) : null,
                    UomId = pol.UomId ?? "",
                    UomCode = pol.Uom?.Code,
                    UomName = pol.Uom?.Name,
                    RequiredQuantity = pol.Quantity,
                    CurrentStock = stockMap.GetValueOrDefault(pol.ProductSkuId, 0),
                    SuggestedQuantity = pol.Quantity,
                    OrderedQuantity = pol.Quantity,
                    PackCount = pol.MustProduce ?? 0,
                    Calc = new PurchaseOrderSuggestionCalcDto
                    {
                        SalesOrderIds = salesOrderIds
                    }
                }).ToList()
            };
        }).ToList();

        return new PurchaseOrderSuggestionsResponseDto
        {
            Date = startUtc,
            Suggestions = suggestions
        };
    }

    private class SupplierExportGroup
    {
        public string SupplierId { get; set; } = "";
        public string SupplierCode { get; set; } = "";
        public string SupplierNameTh { get; set; } = "";
        
        // ✅ NEW Fields for PDF
        public string? SupplierAddress { get; set; }
        public string? SupplierTaxId { get; set; }
        public string? PaymentTerms { get; set; }
        public string PoNumber { get; set; } = ""; 

        public List<ExportRow> Rows { get; set; } = new();
        // ✅ NEW: Track PO IDs for status update
        public List<string> PurchaseOrderIds { get; set; } = new();
    }

    private async Task<List<SupplierExportGroup>> BuildSupplierExportGroupsByDateAsync(DateOnly date)
    {
        var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);
        var thaiOffsetUtc = startUtc.AddHours(-7);

        var rows = await (
            from po in _db.PurchaseOrders.AsNoTracking()
            join pol in _db.PurchaseOrderLines.AsNoTracking() on po.Id equals pol.PurchaseOrderId
            join sup in _db.Suppliers.AsNoTracking() on po.SupplierId equals sup.Id
            join sku in _db.ProductSkus.AsNoTracking() on pol.ProductSkuId equals sku.Id
            join uom in _db.UOMs.AsNoTracking() on pol.UomId equals uom.Id into uomLeft
            from uom in uomLeft.DefaultIfEmpty()
            where po.OrderDate >= thaiOffsetUtc && po.OrderDate < endUtc && (po.Status == "DRAFT" || po.Status == "CONFIRMED" || po.Status == "PRINTED")
            select new
            {
                PurchaseOrderId = po.Id, // ✅ Needed for status update
                SupplierId = sup.Id,
                SupplierCode = sup.Code,
                SupplierName = sup.Name,
                ProductSkuId = sku.Id,
                ProductName = sku.Name,
                pol.UomId,
                UomName = uom != null ? uom.Name : null,
                pol.Quantity
            }
        ).ToListAsync();

        if (rows.Count == 0)
            return new List<SupplierExportGroup>();

        var groups = rows
            .GroupBy(x => new { x.SupplierId, x.SupplierCode })
            .Select(g => new SupplierExportGroup
            {
                SupplierId = g.Key.SupplierId,
                SupplierCode = g.Key.SupplierCode,
                SupplierNameTh = GetMultiLangText(g.First().SupplierName, preferTh: true),
                PurchaseOrderIds = g.Select(x => x.PurchaseOrderId).Distinct().ToList(),
                Rows = g.GroupBy(x => new { x.ProductSkuId, x.UomId })
                    .Select(gg =>
                    {
                        var productNameTh = GetMultiLangText(gg.First().ProductName, preferTh: true);
                        var uomNameTh = gg.First().UomName != null
                            ? GetMultiLangText(gg.First().UomName!, preferTh: true)
                            : "";
                        return new ExportRow
                        {
                            Name = string.IsNullOrWhiteSpace(uomNameTh)
                                ? productNameTh
                                : $"{productNameTh} ({uomNameTh})",
                            Quantity = gg.Sum(r => r.Quantity)
                        };
                    })
                    .OrderBy(x => x.Name)
                    .ToList()
            })
            .OrderBy(x => x.SupplierNameTh)
            .ToList();

        return groups;
    }

    public async Task<List<ExportSupplierPdfInfoDto>> GetSupplierPurchaseOrderPdfListByDateAsync(DateOnly date)
    {
        var groups = await BuildSupplierExportGroupsByDateAsync(date);

        return groups.Select(g =>
        {
            var safeSupplier = SanitizeFileName(
                string.IsNullOrWhiteSpace(g.SupplierNameTh) ? g.SupplierCode : g.SupplierNameTh
            );

            return new ExportSupplierPdfInfoDto
            {
                SupplierId = g.SupplierId,
                SupplierCode = g.SupplierCode,
                SupplierNameTh = g.SupplierNameTh,
                FileName = $"{date:yyyy-MM-dd}_{safeSupplier}.pdf"
            };
        }).ToList();
    }

    public async Task<(byte[] Bytes, string FileName)> ExportSupplierPurchaseOrderPdfByDateAsync(DateOnly date,
        string supplierId)
    {
        var groups = await BuildSupplierExportGroupsByDateAsync(date);
        var g = groups.FirstOrDefault(x => x.SupplierId == supplierId);

        // ✅ Update Status logic for Draft Export (missing until now)
        var poIdsToUpdate = g?.PurchaseOrderIds ?? new List<string>();
        if (poIdsToUpdate.Any())
        {
            var posToUpdate = await _db.PurchaseOrders
                .Where(p => poIdsToUpdate.Contains(p.Id) && (p.Status == "DRAFT" || p.Status == "CONFIRMED")) // ✅ Allow Confirmed -> Printed
                .ToListAsync();
                
            if (posToUpdate.Any())
            {
                foreach(var p in posToUpdate) 
                {
                    p.Status = "PRINTED"; 
                    p.UpdatedAt = DateTime.UtcNow;
                }
                await _db.SaveChangesAsync();
            }
        }

        if (g == null)
            throw new KeyNotFoundException(
                $"No purchase_orders found for supplierId={supplierId} on date={date:yyyy-MM-dd}");

        var pdfBytes = BuildSupplierPdfTemplate(date, g);

        var safeSupplier = SanitizeFileName(
            string.IsNullOrWhiteSpace(g.SupplierNameTh) ? g.SupplierCode : g.SupplierNameTh
        );
        var fileName = $"{date:yyyy-MM-dd}_{safeSupplier}.pdf";

        return (pdfBytes, fileName);
    }

    // ✅ NEW: Export CONFIRMED Purchase Orders PDF by date and supplier
    public async Task<(byte[] Bytes, string FileName)> ExportConfirmedSupplierPurchaseOrderPdfByDateAsync(DateOnly date, string supplierId, string? currentUserId)
    {
        var groups = await BuildConfirmedSupplierExportGroupsByDateAsync(date);
        var g = groups.FirstOrDefault(x => x.SupplierId == supplierId);

        // ✅ Update Status logic:
        // 1. Find all relevant PO IDs (CONFIRMED or PRINTED)
        // 2. Update CONFIRMED -> PRINTED
        
        var poIdsToUpdate = g?.PurchaseOrderIds ?? new List<string>();
        
        if (poIdsToUpdate.Any()) 
        {
            var posToUpdate = await _db.PurchaseOrders
                .Where(p => poIdsToUpdate.Contains(p.Id) && p.Status == "CONFIRMED")
                .ToListAsync();
                
            if (posToUpdate.Any())
            {
                foreach(var p in posToUpdate) 
                {
                    // TODO: DB Constraint 'status_cc' blocks 'PRINTED'. Need migration to allow it.
                    p.Status = "PRINTED"; 
                    p.UpdatedBy = currentUserId; // ✅ Fix FK violation
                    p.UpdatedAt = DateTime.UtcNow;
                }
                await _db.SaveChangesAsync();
            }
        }

        if (g == null)
            throw new KeyNotFoundException($"No CONFIRMED/PRINTED purchase_orders found for supplierId={supplierId} on date={date:yyyy-MM-dd}");

        var pdfBytes = BuildSupplierPdfTemplate(date, g);

        var safeSupplier = SanitizeFileName(
            string.IsNullOrWhiteSpace(g.SupplierNameTh) ? g.SupplierCode : g.SupplierNameTh
        );
        var fileName = $"{date:yyyy-MM-dd}_{safeSupplier}.pdf";

        return (pdfBytes, fileName);
    }

    // ✅ NEW: Build export groups for CONFIRMED POs only
    // ✅ NEW: Build export groups for CONFIRMED POs only
    private async Task<List<SupplierExportGroup>> BuildConfirmedSupplierExportGroupsByDateAsync(DateOnly date)
    {
        var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        // ✅ FIX: Thai day starts 7 hours BEFORE UTC day
        var thaiOffsetUtc = startUtc.AddHours(-7);
        // ✅ FIX: End of Thai day (not UTC day)
        var endUtc = thaiOffsetUtc.AddDays(1);

        var rows = await (
            from po in _db.PurchaseOrders.AsNoTracking()
            join pol in _db.PurchaseOrderLines.AsNoTracking() on po.Id equals pol.PurchaseOrderId
            join sup in _db.Suppliers.AsNoTracking() on po.SupplierId equals sup.Id
            join sku in _db.ProductSkus.AsNoTracking() on pol.ProductSkuId equals sku.Id
            join uom in _db.UOMs.AsNoTracking() on pol.UomId equals uom.Id into uomLeft
            from uom in uomLeft.DefaultIfEmpty()
            // ✅ JOIN SupplierProducts to get UnitPrice
            join sp in _db.SupplierProducts.AsNoTracking()
                 on new { SId = po.SupplierId, PId = pol.ProductSkuId } equals new { SId = sp.SupplierId, PId = sp.ProductSkuId } into spLeft
            from sp in spLeft.DefaultIfEmpty()
            // ✅ Filter by CONFIRMED or PRINTED status (allow re-printing)
            where po.OrderDate >= thaiOffsetUtc && po.OrderDate < endUtc && (po.Status == "CONFIRMED" || po.Status == "PRINTED")
            select new
            {
                PurchaseOrderId = po.Id,
                SupplierId = sup.Id,
                SupplierCode = sup.Code,
                SupplierName = sup.Name,
                // ✅ NEW Fields from Supplier
                SupplierAddress = sup.Address,
                SupplierTaxId = sup.TaxId,
                PaymentTerms = sup.PaymentTerms,
                
                ProductSkuId = sku.Id,
                ProductName = sku.Name,
                UomId = pol.UomId,
                UomName = uom != null ? uom.Name : null,
                Quantity = pol.Quantity,
                // ✅ Price Info
                UnitCost = pol.UnitCost,
                LineCost = pol.LineCost,
                // ✅ Supplier Price (joined)
                SupplierUnitPrice = sp != null ? sp.UnitPrice : 0
            }
        ).ToListAsync();

        if (rows.Count == 0)
            return new List<SupplierExportGroup>();

        var groups = rows
            .GroupBy(x => new { x.SupplierId, x.SupplierCode })
            .Select(g => new SupplierExportGroup
            {
                SupplierId = g.Key.SupplierId,
                SupplierCode = g.Key.SupplierCode,
                SupplierNameTh = GetMultiLangText(g.First().SupplierName, preferTh: true),
                
                // ✅ Map new fields
                SupplierAddress = g.First().SupplierAddress,
                SupplierTaxId = g.First().SupplierTaxId,
                PaymentTerms = g.First().PaymentTerms,
                PoNumber = $"PO-{date:yyyyMMdd}-{g.Key.SupplierCode}", // Generate dummy PO No

                PurchaseOrderIds = g.Select(x => x.PurchaseOrderId).Distinct().ToList(),
                
                // ✅ Use SupplierUnitPrice for grouping and display
                Rows = g.GroupBy(x => new { x.ProductSkuId, x.UomId, UnitCost = x.SupplierUnitPrice > 0 ? x.SupplierUnitPrice : (x.UnitCost ?? 0) })
                    .Select(gg =>
                    {
                        var productNameTh = GetMultiLangText(gg.First().ProductName, preferTh: true);
                        var uomNameTh = gg.First().UomName != null ? GetMultiLangText(gg.First().UomName!, preferTh: true) : "";
                        var qty = gg.Sum(r => r.Quantity);
                        var unitPrice = gg.Key.UnitCost ?? 0;
                        
                        // ✅ Recalculate Amount based on new Unit Price
                        var amount = qty * unitPrice;
                        
                        return new ExportRow
                        {
                            Name = string.IsNullOrWhiteSpace(uomNameTh) ? productNameTh : $"{productNameTh} ({uomNameTh})",
                            Quantity = qty,
                            UnitPrice = unitPrice,
                            Amount = amount
                        };
                    })
                    .OrderBy(x => x.Name)
                    .ToList()
            })
            .OrderBy(x => x.SupplierNameTh)
            .ToList();

        return groups;
    }
    private static byte[] BuildSupplierPdfTemplate(DateOnly date, SupplierExportGroup g)
    {
        var thaiDate = ToThaiDateText(date);
        
        // Buyer Info (Hardcode for now - should come from config)
        var buyerName = "บริษัท เอสโออาร์กรุป";
        var buyerAddress = "123 xxxx xxxx xxx";
        //var buyerTaxId = "TAX ID: 0105555555555";

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36); 
                page.DefaultTextStyle(x => x.FontFamily("TH Sarabun New").FontSize(12));

                // 1. HEADER
                // 1. HEADER
                page.Header().Column(col =>
                {
                    // Title Center
                    col.Item().AlignCenter().Text("Purchase Order").FontSize(24).Bold();
                    
                    col.Item().PaddingTop(20).Row(row => 
                    {
                        // Left Column: Supplier Info & PO No
                        row.RelativeItem().Column(c => 
                        {
                            // Supplier Info
                            c.Item().Text("Supplier Name:").FontSize(10).FontColor(Colors.Grey.Darken2);
                            c.Item().Text(g.SupplierNameTh).Bold().FontSize(12);
                            
                            c.Item().PaddingTop(4).Text("Address:").FontSize(10).FontColor(Colors.Grey.Darken2);
                            if(!string.IsNullOrWhiteSpace(g.SupplierAddress))
                                c.Item().Text(g.SupplierAddress).FontSize(10);
                            else 
                                c.Item().Text("-").FontSize(10);

                            if(!string.IsNullOrWhiteSpace(g.SupplierTaxId))
                                c.Item().PaddingTop(2).Text($"Tax ID: {g.SupplierTaxId}").FontSize(10);
                            
                            // PO No (Left Side according to image)
                            c.Item().PaddingTop(15).Text("PO No.").FontSize(10).Bold();
                            c.Item().Text(g.PoNumber).FontSize(12);
                        });

                        // Right Column: Buyer Info & PO Date
                        row.RelativeItem().PaddingLeft(20).Column(c => 
                        {
                            // Buyer Info
                            c.Item().Text("Buyer Name:").FontSize(10).FontColor(Colors.Grey.Darken2);
                            c.Item().Text(buyerName).Bold().FontSize(12);
                            
                            c.Item().PaddingTop(4).Text("Address:").FontSize(10).FontColor(Colors.Grey.Darken2);
                            c.Item().Text(buyerAddress).FontSize(10);
                            
                            // PO Date (Right Side according to image)
                            c.Item().PaddingTop(15).Text("PO Date").FontSize(10).Bold();
                            c.Item().Text(thaiDate).FontSize(12);
                        });
                    });
                    
                    col.Item().PaddingTop(15).PaddingBottom(10);
                });

                // 2. TABLE
                // 2. TABLE
                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();     // Description (First)
                        columns.ConstantColumn(60);   // Quantity (Second)
                        columns.ConstantColumn(80);   // Unit Price
                        columns.ConstantColumn(80);   // Amount
                    });

                    // Table Header
                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyleHeader).AlignCenter().Text("Description");
                        header.Cell().Element(CellStyleHeader).AlignCenter().Text("Quantity");
                        header.Cell().Element(CellStyleHeader).AlignCenter().Text("Unit Price");
                        header.Cell().Element(CellStyleHeader).AlignCenter().Text("Amount");
                    });

                    // Table Rows
                    foreach (var r in g.Rows)
                    {
                        table.Cell().Element(CellStyle).PaddingLeft(5).Text(r.Name);
                        table.Cell().Element(CellStyle).AlignCenter().Text($"{r.Quantity:N2}");
                        table.Cell().Element(CellStyle).AlignRight().Text($"{r.UnitPrice:N2}");
                        table.Cell().Element(CellStyle).AlignRight().Text($"{r.Amount:N2}");
                    }
                    
                    // Table Footer (Total)
                    var totalAmount = g.Rows.Sum(x => x.Amount);
                    
                    table.Footer(footer => 
                    {
                         footer.Cell().ColumnSpan(3).Element(CellStyleHeader).PaddingLeft(5).Text("Total").Bold();
                         footer.Cell().Element(CellStyleHeader).AlignRight().Text($"{totalAmount:N2}").Bold();
                    });

                    static IContainer CellStyle(IContainer c) => c.Padding(4).Border(0.5f).BorderColor(Colors.Grey.Lighten2);
                    static IContainer CellStyleHeader(IContainer c) => c.Background(Colors.Grey.Lighten3).Padding(4).Border(0.5f).BorderColor(Colors.Grey.Lighten2).DefaultTextStyle(x => x.Bold());
                });

                // 3. FOOTER SECTION
                // 3. FOOTER SECTION
                page.Footer().Column(col => 
                {
                   col.Item().PaddingTop(20).Row(row => 
                   {
                        // Left: Delivery Info
                        row.RelativeItem().Column(c => 
                        {
                            c.Item().Text("Delivery Address").Bold().FontSize(10);
                            c.Item().Text("123 Delivery Road, Bangkok").FontSize(10); // Placeholder
                            
                            // Space for Authorised by
                            c.Item().PaddingTop(30).Text("Authorised by").FontSize(10);
                            c.Item().PaddingTop(20).LineHorizontal(1).LineColor(Colors.Black);
                        });
                        
                        // Right: Delivery Date & Payment Terms
                        row.RelativeItem().PaddingLeft(20).Column(c => 
                        {
                            c.Item().Row(r => 
                            {
                                r.RelativeItem().Text("Delivery Date").Bold().FontSize(10);
                                r.RelativeItem().Text("-").FontSize(10);
                            });
                            
                            c.Item().PaddingTop(5).Row(r => 
                            {
                                r.RelativeItem().Text("Payment Terms").Bold().FontSize(10);
                                r.RelativeItem().Text(g.PaymentTerms ?? "-").FontSize(10);
                            });

                            // Space for Date
                            c.Item().PaddingTop(30).Text("Date:").FontSize(10);
                             c.Item().PaddingTop(20).LineHorizontal(1).LineColor(Colors.Black);
                        });
                   });
                   
                   // Bottom Text
                   col.Item().PaddingTop(20).Text("Original: Supplier / Copy 1: Warehouse / Copy 2: Accounts").FontSize(8).Italic();
                }); 

            });
        });

        return doc.GeneratePdf();
    }

    /// <summary>
    /// ดึงข้อมูล PO สำหรับหน้ารับสินค้า (query จาก purchase_orders + received qty จาก goods_receipt_lines)
    /// ไม่สร้าง goods_receipts records ล่วงหน้า
    /// </summary>
    public async Task<ReceiveViewResponseDto> GetReceiveViewByDateAsync(DateOnly date, string? status = null)
    {
        // ✅ FIX: Calculate strict UTC range for Thai Date (UTC+7)
        // Thai Day starts at Previous Day 17:00 UTC
        var utcMidnight = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var startCheck = utcMidnight.AddHours(-7); // 17:00 previous day
        var endCheck = startCheck.AddDays(1);      // 17:00 current day
        var targetDate = utcMidnight;              // Alias for return object usage

        Console.WriteLine($"[DEBUG] GetReceiveViewByDateAsync Date={date} Status={status}");
        Console.WriteLine($"[DEBUG]   -> Check Range: {startCheck} to {endCheck}");

        var pos = await _db.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.PurchaseOrderLines)
            .Include(po => po.Supplier)
            .Include(po => po.Warehouse)
            // Range check using proper UTC TimeStamps
            .Where(po => po.ExpectedDeliveryDate >= startCheck && po.ExpectedDeliveryDate < endCheck)
            .Where(po => po.Status == "PRINTED" || po.Status == "DRAFT" || po.Status == "CONFIRMED") // Added CONFIRMED as it might be relevant? Code originally had PRINTED or DRAFT
            .OrderBy(po => po.OrderDate)
            .ToListAsync();

        Console.WriteLine($"[DEBUG]   -> DB Returned {pos.Count} POs");

        if (pos.Count == 0)
        {
            return new ReceiveViewResponseDto
            {
                Date = targetDate,
                PurchaseOrders = new List<ReceiveViewPurchaseOrderDto>()
            };
        }

        // 2) ดึง received quantities จาก goods_receipt_lines (ถ้ามี)
        var poLineIds = pos.SelectMany(po => po.PurchaseOrderLines.Select(l => l.Id)).Distinct().ToList();

        var receivedByPoLine = await _db.GoodsReceiptLines
            .AsNoTracking()
            .Where(grl => grl.PoLineId != null && poLineIds.Contains(grl.PoLineId))
            .GroupBy(grl => grl.PoLineId!)
            .Select(g => new { PoLineId = g.Key, TotalReceived = g.Sum(x => x.ReceivedQuantity) })
            .ToDictionaryAsync(x => x.PoLineId, x => x.TotalReceived);

        // 3) ดึงข้อมูล SKU และ UOM
        var skuIds = pos.SelectMany(po => po.PurchaseOrderLines.Select(l => l.ProductSkuId)).Distinct().ToList();
        var uomIds = pos.SelectMany(po => po.PurchaseOrderLines.Select(l => l.UomId)).Distinct().ToList();

        var skus = await _db.ProductSkus
            .AsNoTracking()
            .Where(s => skuIds.Contains(s.Id))
            .Select(s => new { s.Id, s.SkuCode, s.Name })
            .ToDictionaryAsync(s => s.Id, s => s);

        var uoms = await _db.UOMs
            .AsNoTracking()
            .Where(u => uomIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Code, u.Name })
            .ToDictionaryAsync(u => u.Id, u => u);

        // 4) Map to DTOs and Apply Filtering
        var mappedPos = new List<ReceiveViewPurchaseOrderDto>();

        foreach (var po in pos)
        {
            var lines = new List<ReceiveViewLineDto>();
            foreach (var pol in po.PurchaseOrderLines)
            {
                var sku = skus.TryGetValue(pol.ProductSkuId, out var s) ? s : null;
                var uom = pol.UomId != null && uoms.TryGetValue(pol.UomId, out var u) ? u : null;
                var received = receivedByPoLine.TryGetValue(pol.Id, out var r) ? r : 0m;
                var ordered = pol.Quantity;

                // ✅ Status Filtering Logic
                bool isCompleted = received >= ordered;
                if (!string.IsNullOrEmpty(status))
                {
                    if (status.ToLower() == "pending" && isCompleted)
                    {
                        Console.WriteLine($"[DEBUG]   -> Filtering SKIP Pending: {pol.Id} (Rec:{received}/Ord:{ordered})");
                        continue; // Skip completed if asking for pending
                    }
                    if (status.ToLower() == "completed" && !isCompleted)
                    {
                        Console.WriteLine($"[DEBUG]   -> Filtering SKIP Completed: {pol.Id} (Rec:{received}/Ord:{ordered})");
                        continue; // Skip pending if asking for completed
                    }
                }

                lines.Add(new ReceiveViewLineDto
                {
                    PoLineId = pol.Id,
                    PurchaseOrderId = po.Id,
                    ProductSkuId = pol.ProductSkuId,
                    ProductSkuCode = sku?.SkuCode,
                    ProductName = sku?.Name,
                    UomId = pol.UomId,
                    UomCode = uom?.Code,
                    UomName = uom?.Name,
                    OrderedQuantity = ordered,
                    ReceivedQuantity = received,
                    WarehouseId = po.WarehouseId,
                    WarehouseName = po.Warehouse?.Name
                });
            }

            // Only add PO if it has visible lines after filtering
            if (lines.Count > 0)
            {
                mappedPos.Add(new ReceiveViewPurchaseOrderDto
                {
                    PurchaseOrderId = po.Id,
                    SupplierId = po.SupplierId,
                    SupplierName = po.Supplier?.Name,
                    WarehouseId = po.WarehouseId,
                    WarehouseName = po.Warehouse?.Name,
                    OrderDate = po.OrderDate,
                    Status = po.Status,
                    Lines = lines
                });
            }
            else
            {
                 Console.WriteLine($"[DEBUG]   -> PO {po.Id} skipped (0 lines after filter)");
            }
        }
        
        Console.WriteLine($"[DEBUG] Final Result: {mappedPos.Count} POs");

        return new ReceiveViewResponseDto
        {
            Date = targetDate,
            PurchaseOrders = mappedPos
        };
    }

    // ✅ NEW: Export PDF for a SINGLE Purchase Order by ID (not combined by supplier)
    public async Task<(byte[] Bytes, string FileName)> ExportPurchaseOrderPdfByIdAsync(string purchaseOrderId, string? currentUserId)
    {
        // 1. Fetch the PO with its lines
        var po = await _db.PurchaseOrders
            .Include(p => p.Supplier)
            .Include(p => p.PurchaseOrderLines)
                .ThenInclude(l => l.ProductSku)
            .Include(p => p.PurchaseOrderLines)
                .ThenInclude(l => l.Uom)
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId);

        if (po == null)
            throw new KeyNotFoundException($"Purchase Order {purchaseOrderId} not found");

        // 2. Update status to PRINTED if CONFIRMED
        if (po.Status == "CONFIRMED")
        {
            po.Status = "PRINTED";
            po.UpdatedBy = currentUserId;
            po.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        // 3. Get supplier product prices for unit price lookup
        var productSkuIds = po.PurchaseOrderLines.Select(l => l.ProductSkuId).ToList();
        var supplierPrices = await _db.SupplierProducts
            .Where(sp => sp.SupplierId == po.SupplierId && productSkuIds.Contains(sp.ProductSkuId))
            .ToDictionaryAsync(sp => sp.ProductSkuId, sp => sp.UnitPrice);

        // 4. Build SupplierExportGroup for the PDF template
        var supplierNameTh = GetMultiLangText(po.Supplier?.Name, preferTh: true) ?? po.SupplierId;
        var orderDate = DateOnly.FromDateTime(po.OrderDate);

        var exportGroup = new SupplierExportGroup
        {
            SupplierId = po.SupplierId,
            SupplierCode = po.Supplier?.Code ?? "",
            SupplierNameTh = supplierNameTh,
            SupplierAddress = po.Supplier?.Address,
            SupplierTaxId = po.Supplier?.TaxId,
            PaymentTerms = po.Supplier?.PaymentTerms,
            PoNumber = po.Id, // Use actual PO ID
            PurchaseOrderIds = new List<string> { po.Id },
            Rows = po.PurchaseOrderLines.Select(line =>
            {
                var productNameTh = GetMultiLangText(line.ProductSku?.Name, preferTh: true) ?? line.ProductSkuId;
                var uomNameTh = line.Uom != null ? GetMultiLangText(line.Uom.Name, preferTh: true) : "";
                var unitPrice = supplierPrices.TryGetValue(line.ProductSkuId, out var price) ? price : (line.UnitCost ?? 0m);
                var amount = line.Quantity * unitPrice;

                return new ExportRow
                {
                    Name = string.IsNullOrWhiteSpace(uomNameTh) ? productNameTh : $"{productNameTh} ({uomNameTh})",
                    Quantity = line.Quantity,
                    UnitPrice = (decimal)unitPrice,
                    Amount = (decimal)amount
                };
            }).OrderBy(x => x.Name).ToList()
        };

        // 5. Generate PDF
        var pdfBytes = BuildSupplierPdfTemplate(orderDate, exportGroup);

        // 6. Build filename
        var safeSupplier = SanitizeFileName(
            string.IsNullOrWhiteSpace(supplierNameTh) ? po.SupplierId : supplierNameTh
        );
        var fileName = $"{po.Id}_{safeSupplier}.pdf";

        return (pdfBytes, fileName);
    }
}