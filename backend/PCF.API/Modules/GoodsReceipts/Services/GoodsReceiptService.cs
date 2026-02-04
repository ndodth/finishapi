using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.GoodsReceipts.Dtos;
using PCF.API.Modules.PurchaseOrders.Services;
using PCF.API.Modules.PurchaseOrders.Dtos;

namespace PCF.API.Modules.GoodsReceipts.Services;

public class GoodsReceiptService : IGoodsReceiptService
{
    private readonly PCFDbContext _db;
    private readonly IPurchaseOrdersService _poService;

    public GoodsReceiptService(PCFDbContext db, IPurchaseOrdersService poService)
    {
        _db = db;
        _poService = poService;
    }

    public async Task<List<GoodsReceiptDto>> GetOrCreateByDateAsync(DateTime date)
    {
        var (startUtc, endUtc) = ToBangkokDayUtcRange(date);

        // ✅ เรียก Suggestions (logic เดียวกับ PurchaseOrders)
        var dateOnly = DateOnly.FromDateTime(date);
        var sugResp = await _poService.GetPurchaseOrderSuggestionsAsync(dateOnly);

        // ทำ lookup: supplier + sku + uom -> suggestion line
        var sugLookup = BuildSuggestionLookup(sugResp);

        // --- ของเดิม: ดึง PO ของวันนั้น ---
        var pos = await _db.PurchaseOrders
            .AsNoTracking()
            .Include(p => p.PurchaseOrderLines)
            .Where(p => p.OrderDate >= startUtc && p.OrderDate < endUtc)
            .OrderBy(p => p.OrderDate)
            .ToListAsync();

        // ✅ ถ้าไม่มี PO เลย: คืน “Virtual GR” จาก suggestions (format เดิม)
        if (pos.Count == 0)
        {
            return await BuildVirtualReceiptsFromSuggestionsAsync(sugResp, startUtc);
        }

        var poIds = pos.Select(p => p.Id).Distinct().ToList();

        // --- ของเดิม: ensure มี GR สำหรับ PO (ถ้ายังไม่มี) ---
        var existingReceipts = await _db.GoodsReceipts
            .Include(r => r.GoodsReceiptLines)
            .Where(r => r.PurchaseOrderId != null && poIds.Contains(r.PurchaseOrderId))
            .ToListAsync();

        var existingReceiptByPo = existingReceipts
            .Where(r => r.PurchaseOrderId != null)
            .GroupBy(r => r.PurchaseOrderId!)
            .ToDictionary(g => g.Key, g => g.First());

        var now = DateTime.UtcNow;

        foreach (var po in pos)
        {
            if (existingReceiptByPo.ContainsKey(po.Id))
                continue;

            var gr = new GoodsReceipt
            {
                Id = po.Id,
                PurchaseOrderId = po.Id,
                WarehouseId = po.WarehouseId,
                ReceiptDate = now,
                Status = "DRAFT",
                CreatedAt = now,
                UpdatedAt = now
            };

            foreach (var pol in po.PurchaseOrderLines)
            {
                gr.GoodsReceiptLines.Add(new GoodsReceiptLine
                {
                    ReceiptId = gr.Id,
                    PoLineId = pol.Id,
                    ProductSkuId = pol.ProductSkuId,
                    UomId = pol.UomId,
                    ReceivedQuantity = 0m,
                    QualityStatus = "PENDING",
                    CreatedAt = now
                });
            }

            _db.GoodsReceipts.Add(gr);
        }

        await _db.SaveChangesAsync();

        // --- ของเดิม: โหลด GR ของวันนั้นตาม PO ---
        var receipts = await _db.GoodsReceipts
            .AsNoTracking()
            .Include(r => r.GoodsReceiptLines)
            .Where(r => r.PurchaseOrderId != null && poIds.Contains(r.PurchaseOrderId))
            .OrderBy(r => r.ReceiptDate)
            .ToListAsync();

        await EnrichLinesAsync(receipts);

        var dtos = receipts.Select(MapToDto).ToList();

        // ✅ เติมค่าคำนวณลงใน line dto (ยัง format เดิม)
        var poToSupplier = pos
            .Where(p => !string.IsNullOrWhiteSpace(p.Id))
            .ToDictionary(p => p.Id, p => p.SupplierId);

        foreach (var gr in dtos)
        {
            if (string.IsNullOrWhiteSpace(gr.PurchaseOrderId)) continue;
            if (!poToSupplier.TryGetValue(gr.PurchaseOrderId!, out var supplierId)) continue;

            foreach (var line in gr.Lines)
            {
                if (TryGetSuggestionLine(sugLookup, supplierId, line.ProductSkuId, line.UomId, out var sl))
                {
                    line.RequiredQuantity = sl.RequiredQuantity;
                    line.CurrentStock = sl.CurrentStock;
                    line.SuggestedQuantity = sl.SuggestedQuantity;
                    line.PackCount = sl.PackCount;
                }
                else
                {
                    // fallback: match แค่ sku (กันเคส uom ไม่ตรง)
                    if (TryGetSuggestionLineBySkuOnly(sugLookup, supplierId, line.ProductSkuId, out var sl2))
                    {
                        line.RequiredQuantity = sl2.RequiredQuantity;
                        line.CurrentStock = sl2.CurrentStock;
                        line.SuggestedQuantity = sl2.SuggestedQuantity;
                        line.PackCount = sl2.PackCount;
                    }
                }
            }
        }

        return dtos;
    }


    // ✅ ปรับแก้ตรงนี้: รองรับ ADD / RETURN / RESET + stock_lots ตาม requirement
    public async Task<GoodsReceiptDto> UpsertReceiveAsync(GoodsReceiptUpsertReceiveRequest req)
    {
        Console.WriteLine($"[Receive] Mode={req.Mode}, Lines={req.Lines?.Count}");
        if (req.Lines == null || req.Lines.Count == 0)
            throw new ArgumentException("Lines is required.");

        var now = DateTime.UtcNow;
        var requestMode = NormalizeReceiveMode(req.Mode);

        // 1) หา GoodsReceipt ที่ต้องการอัปเดต
        GoodsReceipt? gr = null;

        if (!string.IsNullOrWhiteSpace(req.PurchaseOrderId))
        {
            gr = await _db.GoodsReceipts
                .Include(x => x.GoodsReceiptLines)
                .Where(x => x.PurchaseOrderId == req.PurchaseOrderId)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
        }

        if (gr == null && req.ReceiptDate.HasValue)
        {
            var (startUtc, endUtc) = ToBangkokDayUtcRange(req.ReceiptDate.Value);

            gr = await _db.GoodsReceipts
                .Include(x => x.GoodsReceiptLines)
                .Where(x => x.ReceiptDate >= startUtc && x.ReceiptDate < endUtc)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
        }

        // ✅ ถ้าไม่มี GR สร้างใหม่ (เฉพาะกรณีมี PurchaseOrderId)
        if (gr == null && !string.IsNullOrWhiteSpace(req.PurchaseOrderId))
        {
            // ดึงข้อมูล PO เพื่อสร้าง GR
            var po = await _db.PurchaseOrders
                .AsNoTracking()
                .Include(p => p.PurchaseOrderLines)
                .FirstOrDefaultAsync(p => p.Id == req.PurchaseOrderId);

            if (po == null)
                throw new InvalidOperationException($"PurchaseOrder not found: {req.PurchaseOrderId}");

            // สร้าง GR ใหม่
            gr = new GoodsReceipt
            {
                PurchaseOrderId = po.Id,
                WarehouseId = po.WarehouseId ?? "WH-00001",
                ReceiptDate = now,
                Status = "DRAFT",
                CreatedAt = now,
                UpdatedAt = now
            };

            // สร้าง GR Lines จาก PO Lines
            foreach (var pol in po.PurchaseOrderLines)
            {
                gr.GoodsReceiptLines.Add(new GoodsReceiptLine
                {
                    PoLineId = pol.Id,
                    ProductSkuId = pol.ProductSkuId,
                    UomId = pol.UomId,
                    ReceivedQuantity = 0m,
                    QualityStatus = "PENDING",
                    CreatedAt = now
                });
            }

            _db.GoodsReceipts.Add(gr);
            await _db.SaveChangesAsync();

            Console.WriteLine($"[Receive] Created new GR for PO={req.PurchaseOrderId}, Lines={gr.GoodsReceiptLines.Count}");
        }

        if (gr == null)
            throw new InvalidOperationException("GoodsReceipt not found. Provide purchaseOrderId or receiptDate that matches existing goods_receipts.");

        // warehouse จำเป็นสำหรับ stock_lots
        var warehouseId = gr.WarehouseId ?? "WH-00001";
        //if (string.IsNullOrWhiteSpace(warehouseId))
        //    throw new InvalidOperationException("WarehouseId is required on goods_receipts to update stock_lots.");

        // วันสำหรับ “คืนสินค้า/ลด lot เฉพาะวันนั้น”
        var receiptDateForLot = gr.ReceiptDate;
        var (dayStartUtc, dayEndUtc) = ToBangkokDayUtcRange(receiptDateForLot);

        using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // 2) group per poLineId (ตาม requirement)
            var groups = req.Lines
                .GroupBy(x => (PoLineId: (x.PoLineId ?? string.Empty).Trim(), x.ProductSkuId))
                .ToList();

            foreach (var g in groups)
            {
                var input = g.First();

                if (string.IsNullOrWhiteSpace(input.PoLineId))
                    throw new ArgumentException("PoLineId is required for receiving/returning.");
                if (string.IsNullOrWhiteSpace(input.ProductSkuId))
                    throw new ArgumentException("ProductSkuId is required.");

                var lineMode = string.IsNullOrWhiteSpace(input.LineMode)
                                ? requestMode
                                : NormalizeReceiveMode(input.LineMode);

                // resolve ordered/uom from PO line
                var poInfo = await _db.PurchaseOrderLines
                    .AsNoTracking()
                    .Where(pl => pl.Id == input.PoLineId)
                    .Select(pl => new { pl.Id, pl.ProductSkuId, pl.UomId, pl.Quantity })
                    .FirstOrDefaultAsync();

                if (poInfo == null)
                    throw new InvalidOperationException($"PurchaseOrderLine not found: {input.PoLineId}");

                // enforce SKU matches PO line (กันยิงผิด)
                if (!string.Equals(poInfo.ProductSkuId, input.ProductSkuId, StringComparison.Ordinal))
                    throw new InvalidOperationException($"ProductSkuId mismatch for PoLineId={input.PoLineId}. Expected {poInfo.ProductSkuId}.");

                var resolvedUomId = !string.IsNullOrWhiteSpace(input.UomId) ? input.UomId! : poInfo.UomId;
                var orderedQty = poInfo.Quantity;

                // load receipt lines for that poLineId (old->new)
                var receiptLines = gr.GoodsReceiptLines
                    .Where(l => l.PoLineId == input.PoLineId && l.ProductSkuId == input.ProductSkuId)
                    .OrderBy(l => l.CreatedAt)
                    .ToList();

                if (receiptLines.Count == 0)
                {
                    // สร้าง line ใหม่ให้ 1 แถว (ปกติควรถูกสร้างจาก GetOrCreateByDate แล้ว)
                    var newLine = new GoodsReceiptLine
                    {
                        //Id = $"GRL-{Guid.NewGuid():N}",
                        ReceiptId = gr.Id,
                        PoLineId = input.PoLineId,
                        ProductSkuId = input.ProductSkuId,
                        UomId = resolvedUomId,
                        ReceivedQuantity = 0m,
                        QualityStatus = "PENDING",
                        CreatedAt = now,
                        CreatedBy = null
                    };
                    gr.GoodsReceiptLines.Add(newLine);
                    receiptLines.Add(newLine);
                }
                else
                {
                    // sync uom in case changed
                    foreach (var rl in receiptLines)
                        rl.UomId = resolvedUomId;
                }

                if (lineMode == "ADD")
                {
                    var addQty = input.ReceivedQuantity;
                    if (addQty <= 0m)
                        continue;

                    ApplyAddWithOverflowToLast(receiptLines, orderedQty, addQty);

                    // stock_lots: ADD => create new lot ALWAYS
                    var lotReceivedDateUtc = EnsureUtc(gr.ReceiptDate);
                    await CreateNewLotAsync(
                    productSkuId: input.ProductSkuId,
                    uomId: resolvedUomId,
                    warehouseId: warehouseId,
                    qty: addQty,
                    receivedDateUtc: lotReceivedDateUtc, // ✅ ใช้ receiptDate ของ GR
                    ct: default
                );
                }
                else if (lineMode == "RETURN")
                {
                    var returnQty = input.ReceivedQuantity;
                    if (returnQty <= 0m)
                        continue;

                    ApplyReturnLifo(receiptLines, returnQty);

                    // stock_lots: RETURN => reduce FIFO for only that receipt day
                    await ReduceLotsFifoForDayAsync(
                        productSkuId: input.ProductSkuId,
                        uomId: resolvedUomId,
                        warehouseId: warehouseId,
                        dayStartUtc: dayStartUtc,
                        dayEndUtc: dayEndUtc,
                        returnQty: returnQty,
                        nowUtc: now,
                        ct: default
                    );
                }
                else if (lineMode == "RESET")
                {
                    ApplyReset(receiptLines);

                    // stock_lots: RESET => set qty=0 for that receipt day
                    await ResetLotsForDayAsync(
                        productSkuId: input.ProductSkuId,
                        uomId: resolvedUomId,
                        warehouseId: warehouseId,
                        dayStartUtc: dayStartUtc,
                        dayEndUtc: dayEndUtc,
                        nowUtc: now,
                        ct: default
                    );
                }
                else
                {
                    throw new InvalidOperationException($"Unknown mode: {lineMode}");
                }

                // GoodsReceiptLine ไม่มี UpdatedAt ใน model ปัจจุบัน (commented out)
                // จึงไม่อัปเดต timestamp ที่ระดับ line
            }

            gr.UpdatedAt = now;
            gr.UpdatedBy = null;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var result = await _db.GoodsReceipts
                .AsNoTracking()
                .Include(x => x.GoodsReceiptLines)
                .Where(x => x.Id == gr.Id)
                .FirstAsync();

            await EnrichLinesAsync(new List<GoodsReceipt> { result });
            return MapToDto(result);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ===== NEW HELPERS (Receive modes + StockLots FIFO) =====

    private static string NormalizeReceiveMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
            throw new InvalidOperationException("Receive mode is required.");

        var m = mode.Trim().ToUpperInvariant();
        return m switch
        {
            "ADD" => "ADD",
            "RETURN" => "RETURN",
            "RESET" => "RESET",

            // Backward compatible
            "SET" => "RETURN",

            _ => throw new InvalidOperationException($"Unknown receive mode: '{mode}'")
        };
    }

    /// <summary>
    /// ADD: เติมจนเต็ม ordered ของแต่ละแถวก่อน แล้ว “ส่วนเกิน” ไปรวมที่แถวสุดท้าย
    /// (ในระบบนี้โดยทั่วไปมี 1 แถวต่อ poLineId แต่รองรับหลายแถวไว้ก่อน)
    /// </summary>
    private static void ApplyAddWithOverflowToLast(List<GoodsReceiptLine> linesOldToNew, decimal orderedQty, decimal addQty)
    {
        if (addQty <= 0m) return;

        // เติมทีละแถวให้เต็ม ordered
        for (var i = 0; i < linesOldToNew.Count; i++)
        {
            if (addQty <= 0m) break;

            var line = linesOldToNew[i];
            var current = line.ReceivedQuantity;
            var capacity = orderedQty - current;
            if (capacity <= 0m) continue;

            var x = Math.Min(addQty, capacity);
            line.ReceivedQuantity = current + x;
            addQty -= x;
        }

        // overflow -> last line
        if (addQty > 0m)
        {
            var last = linesOldToNew[^1];
            last.ReceivedQuantity += addQty;
        }
    }

    /// <summary>
    /// RETURN: คืนบางส่วนแบบ LIFO (เริ่มจากแถวล่าสุด) และคืนได้ไม่เกินยอดที่เคยรับ
    /// </summary>
    private static void ApplyReturnLifo(List<GoodsReceiptLine> linesOldToNew, decimal returnQty)
    {
        if (returnQty <= 0m) return;

        var total = linesOldToNew.Sum(x => x.ReceivedQuantity);
        if (returnQty > total)
            throw new InvalidOperationException($"Return quantity {returnQty} exceeds received {total} for PoLineId.");

        var remain = returnQty;
        for (var i = linesOldToNew.Count - 1; i >= 0; i--)
        {
            if (remain <= 0m) break;

            var line = linesOldToNew[i];
            if (line.ReceivedQuantity <= 0m) continue;

            var x = Math.Min(remain, line.ReceivedQuantity);
            line.ReceivedQuantity -= x;
            remain -= x;
        }
    }

    private static void ApplyReset(List<GoodsReceiptLine> lines)
    {
        foreach (var l in lines)
            l.ReceivedQuantity = 0m;
    }

    private async Task CreateNewLotAsync(
        string productSkuId,
        string uomId,
        string? warehouseId,
        decimal qty,
        DateTime receivedDateUtc,
        CancellationToken ct)
    {
        if (qty <= 0m) return;

        var lot = new PCF.API.Models.StockLot
        {
            //Id = Guid.NewGuid().ToString("N"),
            ProductSkuId = productSkuId,
            WarehouseId = warehouseId,
            UomId = uomId,
            Quantity = qty,
            ReceivedDate = receivedDateUtc,
            SourceType = "GOODS_RECEIPT",
            Status = "AVAILABLE",
            IsReject = false,
            CreatedAt = receivedDateUtc,
            UpdatedAt = receivedDateUtc,
            CreatedBy = null,
            UpdatedBy = null
        };

        _db.StockLots.Add(lot);
        await _db.SaveChangesAsync(ct);
    }

    private async Task ReduceLotsFifoForDayAsync(
        string productSkuId,
        string uomId,
        string? warehouseId,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        decimal returnQty,
        DateTime nowUtc,
        CancellationToken ct)
    {
        if (returnQty <= 0m) return;

        var lots = await _db.StockLots
            .Where(x =>
                x.ProductSkuId == productSkuId &&
                (warehouseId == null || x.WarehouseId == warehouseId) &&
                x.UomId == uomId &&
                (x.IsReject == null || x.IsReject == false) &&
                (string.IsNullOrWhiteSpace(x.Status) || x.Status == "AVAILABLE") &&
                x.ReceivedDate >= dayStartUtc && x.ReceivedDate < dayEndUtc
            )
            .OrderBy(x => x.ReceivedDate) // FIFO
            .ThenBy(x => x.CreatedAt)
            .ToListAsync(ct);

        var total = lots.Sum(x => x.Quantity);
        if (returnQty > total)
            throw new InvalidOperationException($"Return quantity {returnQty} exceeds stock lots quantity {total} for the receipt day.");

        var remain = returnQty;
        foreach (var lot in lots)
        {
            if (remain <= 0m) break;
            if (lot.Quantity <= 0m) continue;

            var x = Math.Min(remain, lot.Quantity);
            lot.Quantity -= x;
            lot.UpdatedAt = nowUtc;
            lot.UpdatedBy = null;
            remain -= x;
        }

        await _db.SaveChangesAsync(ct);
    }

    private async Task ResetLotsForDayAsync(
        string productSkuId,
        string uomId,
        string? warehouseId,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        DateTime nowUtc,
        CancellationToken ct)
    {
        var lots = await _db.StockLots
            .Where(x =>
                x.ProductSkuId == productSkuId &&
                (warehouseId == null || x.WarehouseId == warehouseId) &&
                x.UomId == uomId &&
                (x.IsReject == null || x.IsReject == false) &&
                x.Status == "AVAILABLE" &&
                x.ReceivedDate >= dayStartUtc && x.ReceivedDate < dayEndUtc
            )
            .ToListAsync(ct);

        foreach (var lot in lots)
        {
            lot.Quantity = 0m;
            lot.UpdatedAt = nowUtc;
            lot.UpdatedBy = null;
        }

        await _db.SaveChangesAsync(ct);
    }

    private static DateTime EnsureUtc(DateTime dt)
    {
        return dt.Kind switch
        {
            DateTimeKind.Utc => dt,
            DateTimeKind.Local => dt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc) // ถ้า db เก็บแบบไม่มี kind ให้ถือว่าเป็น UTC
        };
    }

    private static (DateTime startUtc, DateTime endUtc) ToBangkokDayUtcRange(DateTime date)
    {
        // Asia/Bangkok is UTC+7 (no DST)
        var bkkOffset = TimeSpan.FromHours(7);

        // Normalize input:
        // - If date is Utc => convert to Bangkok local time first
        // - If date is Local => convert to Bangkok local time by treating as local moment
        // - If Unspecified => treat as Bangkok local date/time (common for "2025-12-23")
        DateTime bangkokLocal;

        if (date.Kind == DateTimeKind.Utc)
        {
            // Convert UTC moment to Bangkok local moment
            bangkokLocal = (date + bkkOffset);
        }
        else if (date.Kind == DateTimeKind.Local)
        {
            // Convert local moment to UTC then to Bangkok local
            var utc = date.ToUniversalTime();
            bangkokLocal = utc + bkkOffset;
        }
        else
        {
            // Unspecified => assume it's already Bangkok local time
            bangkokLocal = DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
        }

        // Take Bangkok "date" (00:00) boundary
        var localStart = new DateTime(bangkokLocal.Year, bangkokLocal.Month, bangkokLocal.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var localEnd = localStart.AddDays(1);

        // Convert Bangkok local boundaries -> UTC
        var startUtc = new DateTimeOffset(localStart, bkkOffset).UtcDateTime;
        var endUtc = new DateTimeOffset(localEnd, bkkOffset).UtcDateTime;

        return (startUtc, endUtc);
    }


    internal class PoLineEnrichInfo
    {
        public string Id { get; set; } = null!;
        public decimal Quantity { get; set; }
        public string ProductSkuId { get; set; } = null!;
        public string UomId { get; set; } = null!;
        public MultiLangString ProductName { get; set; } = new();
        public MultiLangString UomName { get; set; } = new();
    }

    private async Task EnrichLinesAsync(List<GoodsReceipt> receipts)
    {
        var poLineIds = receipts
            .SelectMany(r => r.GoodsReceiptLines)
            .Select(l => l.PoLineId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList()!;

        if (poLineIds.Count == 0) return;

        var poLineInfo = await _db.PurchaseOrderLines
            .AsNoTracking()
            .Where(pl => poLineIds.Contains(pl.Id))
            .Select(pl => new PoLineEnrichInfo
            {
                Id = pl.Id,
                Quantity = pl.Quantity,
                ProductSkuId = pl.ProductSkuId,
                UomId = pl.UomId,
                ProductName = pl.ProductSku.Name,
                UomName = pl.Uom.Name
            })
            .ToDictionaryAsync(x => x.Id);

        _poLineInfo = poLineInfo;
    }

    private Dictionary<string, PoLineEnrichInfo>? _poLineInfo;

    private GoodsReceiptDto MapToDto(GoodsReceipt r)
    {
        return new GoodsReceiptDto
        {
            Id = r.Id,
            PurchaseOrderId = r.PurchaseOrderId,
            WarehouseId = r.WarehouseId,
            ReceiptDate = r.ReceiptDate,
            InvoiceNo = r.InvoiceNo,
            DeliveryNoteNo = r.DeliveryNoteNo,
            Status = r.Status,
            //ReceivedBy = r.ReceivedBy,
            Notes = r.Notes,
            Lines = r.GoodsReceiptLines
                .OrderBy(l => l.Id)
                .Select(l =>
                {
                    PoLineEnrichInfo? info = null;
                    if (!string.IsNullOrWhiteSpace(l.PoLineId) && _poLineInfo != null)
                    {
                        _poLineInfo.TryGetValue(l.PoLineId!, out info);
                    }

                    return new GoodsReceiptLineDto
                    {
                        Id = l.Id,
                        ReceiptId = l.ReceiptId,
                        PoLineId = l.PoLineId,

                        ProductSkuId = l.ProductSkuId,
                        ReceivedQuantity = l.ReceivedQuantity,
                        UomId = l.UomId,

                        OrderedQuantity = info?.Quantity ?? 0m,
                        ProductName = info?.ProductName ?? new(),
                        UomName = info?.UomName ?? new(),

                        LotNo = l.LotNo,
                        ManufactureDate = l.ManufactureDate,
                        ExpiryDate = l.ExpiryDate,
                        StockLotId = l.StockLotId,
                        QualityStatus = l.QualityStatus,
                        Notes = l.Notes
                    };
                })
                .ToList()
        };
    }

    private static string Key(string supplierId, string skuId, string? uomId)
    => $"{supplierId}||{skuId}||{(uomId ?? "")}";

    private static Dictionary<string, PurchaseOrderLineSuggestionDto> BuildSuggestionLookup(PurchaseOrderSuggestionsResponseDto resp)
    {
        var dict = new Dictionary<string, PurchaseOrderLineSuggestionDto>();

        foreach (var s in resp.Suggestions)
        {
            foreach (var l in s.Lines)
            {
                dict[Key(s.SupplierId, l.ProductSkuId, l.UomId)] = l;
            }
        }

        return dict;
    }

    private static bool TryGetSuggestionLine(
        Dictionary<string, PurchaseOrderLineSuggestionDto> lookup,
        string supplierId,
        string skuId,
        string? uomId,
        out PurchaseOrderLineSuggestionDto line)
    {
        return lookup.TryGetValue(Key(supplierId, skuId, uomId), out line!);
    }

    private static bool TryGetSuggestionLineBySkuOnly(
        Dictionary<string, PurchaseOrderLineSuggestionDto> lookup,
        string supplierId,
        string skuId,
        out PurchaseOrderLineSuggestionDto line)
    {
        // เลือกตัวแรกที่ match sku ภายใต้ supplier เดียวกัน
        var prefix = $"{supplierId}||{skuId}||";
        foreach (var kv in lookup)
        {
            if (kv.Key.StartsWith(prefix))
            {
                line = kv.Value;
                return true;
            }
        }

        line = null!;
        return false;
    }

    private async Task<List<GoodsReceiptDto>> BuildVirtualReceiptsFromSuggestionsAsync(
        PurchaseOrderSuggestionsResponseDto sugResp,
        DateTime receiptDateUtc)
    {
        // เตรียม enrich ชื่อสินค้า/หน่วย (2 ภาษา) ให้เหมือน GR ปกติ
        var skuIds = sugResp.Suggestions
            .SelectMany(s => s.Lines)
            .Select(l => l.ProductSkuId)
            .Distinct()
            .ToList();

        var uomIds = sugResp.Suggestions
            .SelectMany(s => s.Lines)
            .Select(l => l.UomId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList()!;

        var skuNameMap = await _db.ProductSkus
            .AsNoTracking()
            .Where(x => skuIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        var uomNameMap = await _db.UOMs
            .AsNoTracking()
            .Where(x => uomIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        var result = new List<GoodsReceiptDto>();

        foreach (var s in sugResp.Suggestions)
        {
            var grId = $"VGR-{receiptDateUtc:yyyyMMdd}-{s.SupplierId}";
            var warehouseId = (string?)null;//s.Lines.Select(x => x.WarehouseId).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

            var gr = new GoodsReceiptDto
            {
                Id = grId,
                PurchaseOrderId = null,
                WarehouseId = warehouseId,
                ReceiptDate = receiptDateUtc,
                InvoiceNo = null,
                DeliveryNoteNo = null,
                Status = "DRAFT",
                Notes = null,
                Lines = new List<GoodsReceiptLineDto>()
            };

            int i = 0;
            foreach (var l in s.Lines)
            {
                i++;
                var lineId = $"{grId}-L{i:000}";

                skuNameMap.TryGetValue(l.ProductSkuId, out var pname);
                if (pname == null) pname = new();

                MultiLangString uname = new();
                if (!string.IsNullOrWhiteSpace(l.UomId) && uomNameMap.TryGetValue(l.UomId!, out var u))
                    uname = u ?? new();

                gr.Lines.Add(new GoodsReceiptLineDto
                {
                    Id = lineId,
                    ReceiptId = grId,
                    PoLineId = null,

                    ProductSkuId = l.ProductSkuId,
                    UomId = l.UomId,
                    ReceivedQuantity = 0m,

                    // ให้ ordered = ordered จาก suggestions (ค่าเริ่มต้นที่ user ปรับได้)
                    OrderedQuantity = l.OrderedQuantity,
                    ProductName = pname,
                    UomName = uname,

                    QualityStatus = "PENDING",

                    // ✅ ค่าคำนวณจาก suggestions
                    RequiredQuantity = l.RequiredQuantity,
                    CurrentStock = l.CurrentStock,
                    SuggestedQuantity = l.SuggestedQuantity,
                    PackCount = l.PackCount
                });
            }

            result.Add(gr);
        }

        return result;
    }

}
