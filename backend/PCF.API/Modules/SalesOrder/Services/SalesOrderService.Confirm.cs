using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.SalesOrder.Dtos;

namespace PCF.API.Modules.SalesOrder.Services;

public partial class SalesOrderService
{
    public async Task<SalesOrderConfirmResponse> ConfirmAsync(string salesOrderId, string currentUserId, bool allowMissingSuppliers)
    {
        if (string.IsNullOrWhiteSpace(salesOrderId))
            throw new InvalidOperationException("salesOrderId is required.");

        var now = DateTime.UtcNow;

        // 1) Load SalesOrder + Lines
        var so = await _context.SalesOrders
            .Include(x => x.SalesOrderLines)
            .FirstOrDefaultAsync(x => x.Id == salesOrderId);

        if (so == null)
            throw new InvalidOperationException($"SalesOrder not found: {salesOrderId}");

        if (so.SalesOrderLines == null || so.SalesOrderLines.Count == 0)
            throw new InvalidOperationException($"SalesOrder has no lines: {salesOrderId}");

        // ✅ กัน confirm ซ้ำ “ของ SO เดิม” (ถ้าไม่ต้องการกันซ้ำ บอกผม เดี๋ยวตัดออก)
        var marker = $"[SO_ID:{so.Id}]";
        var alreadyCreated = await _context.PurchaseOrders
            .AsNoTracking()
            .AnyAsync(p => p.Notes != null && p.Notes.Contains(marker));

        if (alreadyCreated)
        {
            // optional: ensure SO status
            if (!string.Equals(so.Status, "CONFIRMED", StringComparison.OrdinalIgnoreCase))
            {
                so.Status = "CONFIRMED";
                so.UpdatedAt = now;
                so.UpdatedBy = null;
                await _context.SaveChangesAsync();
            }

            return new SalesOrderConfirmResponse
            {
                SalesOrderId = so.Id,
                NewStatus = so.Status ?? "CONFIRMED",
                CreatedPurchaseOrderCount = 0,
                PurchaseOrders = new List<CreatedPurchaseOrderDto>(),
                Warnings = new List<string> { $"Purchase orders already created for salesOrderId={so.Id}. Skipped creation." },
                SkippedMaterials = new List<string>()
            };
        }

        var errors = new List<string>();
        var warnings = new List<string>();
        var skippedMaterials = new HashSet<string>();

        // ✅ แนวคิดใหม่: แตก PO ใหม่ “ตาม SalesOrderLine” (แม้ supplier เดียวกันก็จะได้ PO ใหม่)
        // key = (supplierId, orderType(product_type), soLineId) -> list of materials rows
        var grouped = new Dictionary<(string SupplierId, string OrderType, string SoLineId),
            List<(string MaterialId, string UomId, decimal Qty)>>();

        // 2) Prepare product ids from SO lines
        var soProductIds = so.SalesOrderLines
            .Where(l => !string.IsNullOrWhiteSpace(l.ProductSkuId))
            .Select(l => l.ProductSkuId)
            .Distinct()
            .ToList();

        // 3) ACTIVE BOMs
        var activeBoms = await _context.Boms
            .AsNoTracking()
            .Where(b => soProductIds.Contains(b.ProductSkuId) && b.Status == "ACTIVE")
            .Select(b => new { b.Id, b.ProductSkuId })
            .ToListAsync();

        var bomByProduct = activeBoms
            .GroupBy(x => x.ProductSkuId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());

        var bomIds = activeBoms.Select(x => x.Id).Distinct().ToList();

        // 4) BOM lines
        var bomLines = await _context.BomLines
            .AsNoTracking()
            .Where(bl => bomIds.Contains(bl.BomId))
            .Select(bl => new { bl.BomId, bl.MaterialId, bl.Quantity, bl.UomId })
            .ToListAsync();

        var bomLinesByBomId = bomLines
            .GroupBy(x => x.BomId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var materialIds = bomLines.Select(x => x.MaterialId).Distinct().ToList();

        // 5) material -> product_type (ใช้เป็น order_type)
        var materialSkuInfo = await _context.ProductSkus
            .AsNoTracking()
            .Where(p => materialIds.Contains(p.Id))
            .Select(p => new { p.Id, p.ProductType })
            .ToListAsync();

        var materialTypeMap = materialSkuInfo.ToDictionary(x => x.Id, x => x.ProductType);

        // 6) supplier_products: material -> suppliers
        var supplierProducts = await _context.SupplierProducts
            .AsNoTracking()
            .Where(sp => materialIds.Contains(sp.ProductSkuId))
            .Select(sp => new { sp.ProductSkuId, sp.SupplierId })
            .ToListAsync();

        // ✅ deterministic: เลือก supplier ตัวแรกเสมอ (เรียงแล้ว)
        var supplierMap = supplierProducts
            .GroupBy(x => x.ProductSkuId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.SupplierId)
                      .Where(id => !string.IsNullOrWhiteSpace(id))
                      .Distinct()
                      .OrderBy(id => id)
                      .ToList()
            );

        // 7) Expand SO lines -> BOM -> materials
        foreach (var line in so.SalesOrderLines)
        {
            if (string.IsNullOrWhiteSpace(line.Id))
            {
                errors.Add($"SalesOrderLine missing id. so_id={so.Id}");
                continue;
            }

            if (string.IsNullOrWhiteSpace(line.ProductSkuId))
            {
                errors.Add($"SalesOrderLine has empty product_sku_id. so_id={so.Id}, line_id={line.Id}");
                continue;
            }

            if (!bomByProduct.TryGetValue(line.ProductSkuId, out var bomIdList) || bomIdList.Count == 0)
            {
                errors.Add($"No ACTIVE BOM for product_sku_id: {line.ProductSkuId} (so_line_id={line.Id})");
                continue;
            }

            if (bomIdList.Count > 1)
            {
                errors.Add($"Multiple ACTIVE BOM found for product_sku_id {line.ProductSkuId}: [{string.Join(",", bomIdList)}]");
                continue;
            }

            var bomId = bomIdList[0];

            if (!bomLinesByBomId.TryGetValue(bomId, out var blines) || blines.Count == 0)
            {
                errors.Add($"BOM has no bom_lines. bom_id={bomId}, product_sku_id={line.ProductSkuId}");
                continue;
            }

            foreach (var bl in blines)
            {
                if (string.IsNullOrWhiteSpace(bl.MaterialId) || string.IsNullOrWhiteSpace(bl.UomId))
                {
                    errors.Add($"BOM line missing material_id/uom_id. bom_id={bomId}");
                    continue;
                }

                if (!materialTypeMap.TryGetValue(bl.MaterialId, out var orderType) || string.IsNullOrWhiteSpace(orderType))
                {
                    errors.Add($"Material not found in product_skus or missing product_type. material_id={bl.MaterialId}, bom_id={bomId}");
                    continue;
                }

                if (!supplierMap.TryGetValue(bl.MaterialId, out var suppliers) || suppliers.Count == 0)
                {
                    var msg = $"No supplier found in supplier_products for material_id={bl.MaterialId} (bom_id={bomId}, so_line={line.Id})";

                    if (!allowMissingSuppliers)
                        errors.Add(msg);
                    else
                    {
                        warnings.Add(msg);
                        skippedMaterials.Add(bl.MaterialId);
                    }

                    continue;
                }

                // ✅ multiple suppliers -> pick first
                var supplierId = suppliers[0];
                if (suppliers.Count > 1)
                {
                    warnings.Add($"Multiple suppliers found for material_id={bl.MaterialId}: [{string.Join(",", suppliers)}] -> picked: {supplierId}");
                }

                var requiredQty = bl.Quantity * line.Quantity;
                if (requiredQty <= 0)
                {
                    errors.Add($"Computed requiredQty <= 0 for material_id={bl.MaterialId}. bom_qty={bl.Quantity}, so_line_qty={line.Quantity}");
                    continue;
                }

                // ✅ แตก PO ใหม่ต่อ soLineId (แม้ supplier เดียวกันก็จะเป็นคนละ PO)
                var gkey = (SupplierId: supplierId, OrderType: orderType, SoLineId: line.Id);

                if (!grouped.TryGetValue(gkey, out var list))
                {
                    list = new List<(string MaterialId, string UomId, decimal Qty)>();
                    grouped[gkey] = list;
                }

                list.Add((bl.MaterialId, bl.UomId, requiredQty));
            }
        }

        if (errors.Count > 0)
            throw new InvalidOperationException("Confirm failed: " + string.Join(" | ", errors));

        // 8) Create PO / PO Lines (ภายใน PO ต้อง merge กันชน unique)
        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var created = new List<CreatedPurchaseOrderDto>();

            foreach (var kv in grouped)
            {
                var supplierId = kv.Key.SupplierId;
                var orderType = kv.Key.OrderType;
                var soLineId = kv.Key.SoLineId;
                var items = kv.Value;

                var po = new PurchaseOrder
                {
                    Id = null!,
                    SupplierId = supplierId,
                    Status = "DRAFT",
                    OrderType = orderType,
                    OrderDate = so.OrderDate,

                    // marker กัน confirm ซ้ำ + trace line
                    Notes = $"Generated from SalesOrder {so.Id} {marker} [SO_LINE:{soLineId}]",

                    CreatedAt = now,
                    CreatedBy = null,
                    UpdatedAt = now,
                    UpdatedBy = null
                };

                _context.PurchaseOrders.Add(po);

                // ✅ Merge ภายใน PO (กัน purchase_order_lines_uq)
                // - ถ้า unique เป็น (po_id, product_sku_id) จะ merge ด้วย materialId
                // - ถ้า unique เป็น (po_id, product_sku_id, uom_id) ก็ยังปลอดภัย เพราะ merge ข้างในด้วย key ที่เหมาะสม
                var poLineMap = new Dictionary<string, PurchaseOrderLine>(); // key = MaterialId

                foreach (var it in items)
                {
                    if (string.IsNullOrWhiteSpace(it.MaterialId) || string.IsNullOrWhiteSpace(it.UomId))
                        continue;

                    if (poLineMap.TryGetValue(it.MaterialId, out var existing))
                    {
                        // ถ้า uom ต่างกัน แต่ DB unique อาจไม่รวม uom -> ต้องเตือน และยึด uom เดิม
                        if (!string.Equals(existing.UomId, it.UomId, StringComparison.OrdinalIgnoreCase))
                        {
                            warnings.Add(
                                $"UOM conflict in same PO: material_id={it.MaterialId}, existing_uom={existing.UomId}, new_uom={it.UomId}. " +
                                $"Merged qty into existing line (kept existing uom)."
                            );
                        }

                        existing.Quantity += it.Qty;
                    }
                    else
                    {
                        var pol = new PurchaseOrderLine
                        {
                            Id = null!,
                            PurchaseOrder = po,
                            ProductSkuId = it.MaterialId,
                            UomId = it.UomId,
                            Quantity = it.Qty,

                            CreatedAt = now,
                            //CreatedBy = null,
                            //UpdatedAt = now,
                            //UpdatedBy = null
                        };

                        poLineMap[it.MaterialId] = pol;
                        _context.PurchaseOrderLines.Add(pol);
                    }
                }

                await _context.SaveChangesAsync();

                created.Add(new CreatedPurchaseOrderDto
                {
                    PurchaseOrderId = po.Id,
                    SupplierId = supplierId,
                    OrderType = orderType,
                    LineCount = poLineMap.Count
                });
            }

            // บันทึก warnings ลง sales_orders.notes
            if (warnings.Count > 0)
            {
                var warnText = $"[WARN confirm] {string.Join(" ; ", warnings)}";
                so.Notes = string.IsNullOrWhiteSpace(so.Notes) ? warnText : (so.Notes + "\n" + warnText);
            }

            // update SO status
            so.Status = "CONFIRMED";
            so.UpdatedAt = now;
            so.UpdatedBy = null;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return new SalesOrderConfirmResponse
            {
                SalesOrderId = so.Id,
                NewStatus = so.Status,
                CreatedPurchaseOrderCount = created.Count,
                PurchaseOrders = created,
                Warnings = warnings,
                SkippedMaterials = skippedMaterials.ToList()
            };
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }


    public async Task<SalesOrderUpdateResponse> UpdateDraftAsync(string salesOrderId, SalesOrderUpdateRequest req, string currentUserId)
    {
        if (string.IsNullOrWhiteSpace(salesOrderId))
            throw new InvalidOperationException("salesOrderId is required.");
        if (req == null)
            throw new InvalidOperationException("Request body is required.");
        if (req.Lines == null || req.Lines.Count == 0)
            throw new InvalidOperationException("Lines is required.");

        // โหลด SO + Lines
        var so = await _context.SalesOrders
            .Include(x => x.SalesOrderLines)
            .FirstOrDefaultAsync(x => x.Id == salesOrderId);

        if (so == null)
            throw new InvalidOperationException($"SalesOrder not found: {salesOrderId}");

        // ✅ Relaxed Validation: Allow edit if DRAFT OR (CONFIRMED and No PO)
        var isDraft = string.Equals(so.Status, "DRAFT", StringComparison.OrdinalIgnoreCase);
        if (!isDraft)
        {
            var isConfirmed = string.Equals(so.Status, "CONFIRMED", StringComparison.OrdinalIgnoreCase);
            var marker = $"[SO_ID:{so.Id}]";
            var hasPo = await _context.PurchaseOrders
                .AsNoTracking()
                .AnyAsync(p => p.Notes != null && p.Notes.Contains(marker));

            if (!(isConfirmed && !hasPo))
            {
                throw new InvalidOperationException($"SalesOrder status restriction: current={so.Status}, hasPo={hasPo}. (Must be DRAFT, or CONFIRMED with no PO)");
            }
        }

        // validate FK หลักๆ กันพังตอน save
        var customerOk = await _context.Customers.AsNoTracking().AnyAsync(x => x.Id == req.CustomerId);
        if (!customerOk) throw new InvalidOperationException($"CustomerId not found: {req.CustomerId}");

        if (!string.IsNullOrWhiteSpace(req.WarehouseId))
        {
            var whOk = await _context.Warehouses.AsNoTracking().AnyAsync(x => x.Id == req.WarehouseId);
            if (!whOk) throw new InvalidOperationException($"WarehouseId not found: {req.WarehouseId}");
        }

        var skuIds = req.Lines.Select(l => l.ProductSkuId).Distinct().ToList();
        var uomIds = req.Lines.Select(l => l.UomId).Distinct().ToList();

        var foundSkus = await _context.ProductSkus.AsNoTracking()
            .Where(x => skuIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();
        var missingSkus = skuIds.Except(foundSkus).ToList();
        if (missingSkus.Count > 0)
            throw new InvalidOperationException($"ProductSkuId not found: {string.Join(", ", missingSkus)}");

        var foundUoms = await _context.UOMs.AsNoTracking()
            .Where(x => uomIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();
        var missingUoms = uomIds.Except(foundUoms).ToList();
        if (missingUoms.Count > 0)
            throw new InvalidOperationException($"UomId not found: {string.Join(", ", missingUoms)}");

        var now = DateTime.UtcNow;

        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            // 1) Update header
            so.CustomerId = req.CustomerId;
            so.WarehouseId = req.WarehouseId;
            if (req.OrderDate.HasValue) so.OrderDate = DateTime.SpecifyKind(req.OrderDate.Value, DateTimeKind.Utc);
            so.DeliveryDate = req.DeliveryDate.HasValue 
                ? DateTime.SpecifyKind(req.DeliveryDate.Value, DateTimeKind.Utc) 
                : null;
            so.PaymentTerms = req.PaymentTerms;
            so.Notes = req.Notes;
            so.UpdatedAt = now;
            //so.UpdatedBy = currentUserId; // ถ้าไม่อยากชน FK ที่อื่นให้ใช้ null ได้

            // 2) Replace lines (ลบของเดิม)
            if (so.SalesOrderLines != null && so.SalesOrderLines.Count > 0)
                _context.SalesOrderLines.RemoveRange(so.SalesOrderLines);

            await _context.SaveChangesAsync();

            // 3) Insert lines ใหม่
            decimal total = 0m;

            // ✅ ดึง SellingPrice จาก ProductSku สำหรับ SKU ที่ไม่มี UnitPrice
            var skuIdsNeedingPrice = req.Lines
                .Where(line => (!line.UnitPrice.HasValue || line.UnitPrice.Value == 0))
                .Select(line => line.ProductSkuId)
                .Distinct()
                .ToList();

            var skuPrices = new Dictionary<string, decimal>();
            if (skuIdsNeedingPrice.Count > 0)
            {
                skuPrices = await _context.ProductSkus
                    .AsNoTracking()
                    .Where(s => skuIdsNeedingPrice.Contains(s.Id) && s.SellingPrice.HasValue)
                    .ToDictionaryAsync(s => s.Id, s => s.SellingPrice ?? 0m);
            }

            foreach (var l in req.Lines)
            {
                var qty = l.Quantity;
                // ✅ ถ้า UnitPrice ไม่ได้ส่งมา หรือเป็น 0 ให้ใช้ SellingPrice จาก ProductSku
                var unitPrice = l.UnitPrice.HasValue && l.UnitPrice.Value > 0
                    ? l.UnitPrice.Value
                    : (skuPrices.TryGetValue(l.ProductSkuId, out var sellingPrice) ? sellingPrice : 0m);
                var discountPercent = l.DiscountPercent ?? 0m;
                var discountAmount = l.DiscountAmount ?? 0m;

                var baseAmount = qty * unitPrice;
                var lineTotal = l.LineTotal ?? (baseAmount - (baseAmount * (discountPercent / 100m)) - discountAmount);

                total += lineTotal;

                var newline = new SalesOrderLine
                {
                    Id = null!,               // ✅ DB generate
                    OrderId = so.Id,
                    ProductSkuId = l.ProductSkuId,
                    Quantity = l.Quantity,
                    UomId = l.UomId,
                    UnitPrice = unitPrice,
                    DiscountPercent = l.DiscountPercent,
                    DiscountAmount = l.DiscountAmount,
                    LineTotal = lineTotal,
                    Notes = l.Notes,
                    DocNo = l.DocNo,
                    WarehouseId = l.WarehouseId,
                    RegionId = l.RegionId,
                    CommissionPercent = l.CommissionPercent,
                    CommissionAmount = l.CommissionAmount,
                    Payback = l.Payback
                };

                _context.SalesOrderLines.Add(newline);
            }

            // 4) Update total_amount
            so.TotalAmount = total;
            so.UpdatedAt = now;
            //so.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return new SalesOrderUpdateResponse
            {
                Id = so.Id,
                Status = so.Status,
                TotalAmount = so.TotalAmount,
                LineCount = req.Lines.Count
            };
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
    public async Task CancelAsync(string salesOrderId, string currentUserId)
    {
        var so = await _context.SalesOrders.FirstOrDefaultAsync(x => x.Id == salesOrderId);
        if (so == null) throw new InvalidOperationException($"SalesOrder not found: {salesOrderId}");

        if (string.Equals(so.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase))
            return; // Already cancelled

        // Block if PO exists
        var marker = $"[SO_ID:{so.Id}]";
        var hasPo = await _context.PurchaseOrders
            .AsNoTracking()
            .AnyAsync(p => p.Notes != null && p.Notes.Contains(marker));

        if (hasPo)
            throw new InvalidOperationException($"Cannot cancel SalesOrder because PurchaseOrders exist. Please delete PO first.");

        so.Status = "CANCELLED";
        so.UpdatedAt = DateTime.UtcNow;
        // so.UpdatedBy = currentUserId; 
        
        await _context.SaveChangesAsync();
    }
}
