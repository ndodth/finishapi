using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Dashboard.Dtos;

namespace PCF.API.Modules.Dashboard.Services;

public class DashboardService(PCFDbContext context) : IDashboardService
{
    public async Task<DashboardOverviewResponse> GetOverviewAsync(
        string date, int days, int take, int top, string lang, CancellationToken ct)
    {
        // keep legacy query params but clamp the ones that matter
        days = Math.Max(1, days);

        // We'll use fixed "Top N" per requirement
        var topCustomers = 10;
        var topLowStock = 10;
        var topPie = 5;

        // Cost window for stock value (D1)
        var costWindowDays = 90;

        var (startUtc, endUtc) = BuildUtcRange(date);
        var seriesStartUtc = startUtc.AddDays(-(days - 1));
        var costStartUtc = endUtc.AddDays(-costWindowDays);

        (string En, string Th) GetLabels(MultiLangString? s, string fallback)
        {
            if (s == null) return (fallback, fallback);
            // Reverted swap: En is En, Th is Th
            return (s.En ?? fallback, s.Th ?? fallback);
        }

        var dict = new Dictionary<string, (string En, string Th)>
        {
            { "Others", ("Others", "อื่นๆ") },
            { "Low Stock", ("Low Stock", "สินค้าใกล้หมด") },
            { "Normal", ("Normal", "ปกติ") },
            { "UNKNOWN", ("Unknown", "ไม่ระบุ") },
            { "FINISHED_GOOD", ("Finished Good", "สินค้าสำเร็จรูป") },
            { "RAW_MATERIAL", ("Raw Material", "วัตถุดิบ") },
            { "SERVICE", ("Service", "บริการ") },
            { "S.O.R.", ("S.O.R.", "สินค้าฝากขาย") }
        };

        (string En, string Th) GetTrLabels(string key)
        {
            if (string.IsNullOrEmpty(key)) return (key, key);
            if (dict.TryGetValue(key, out var val))
            {
                return val;
            }
            return (key, key);
        }

        // Reverted swap: En is En, Th is Th
        string L(MultiLangString? s) => (lang?.ToLowerInvariant() == "en") ? (s?.En ?? s?.Th ?? "") : (s?.Th ?? s?.En ?? "");
        string Tr(string key) {
            var (en, th) = GetTrLabels(key);
            return (lang?.ToLowerInvariant() == "en") ? en : th;
        }

        // ---------------- KPI (keep only required cards) ----------------
        // NOTE: SO/PO are counted as "ยอดจริง" = CONFIRMED (per your rule)
        var salesOrdersToday = await context.SalesOrders.AsNoTracking()
            .CountAsync(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] { "CONFIRMED", "COMPLETED" }.Contains(x.Status), ct);

        var purchaseOrdersToday = await context.PurchaseOrders.AsNoTracking()
            .CountAsync(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] {"PRINTED","CONFIRMED"}.Contains(x.Status), ct);

        var goodsReceiptsToday = await context.GoodsReceipts.AsNoTracking()
            .CountAsync(x => x.ReceiptDate >= seriesStartUtc && x.ReceiptDate < endUtc, ct);

        var deliveryRoundsToday = await context.DeliveryRounds.AsNoTracking()
            .CountAsync(x => x.RoundDate >= seriesStartUtc && x.RoundDate < endUtc, ct);

        // Interpret "รายการรอ QC" as Production Batches in QC_PENDING
        var pendingQcLines = await context.ProductionBatches.AsNoTracking()
            .CountAsync(x => x.Status == "QC_PENDING", ct);

        // ---------------- A1) Received per day (StockLots) ----------------
        var receivedPerDayRaw = await context.StockLots.AsNoTracking()
            .Where(x => x.ReceivedDate >= seriesStartUtc && x.ReceivedDate < endUtc)
            .GroupBy(x => x.ReceivedDate.Date)
            .Select(g => new { Day = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToListAsync(ct);

        // build dense series
        var receivedPerDay = new List<DateValuePointDto>(days);
        for (var i = 0; i < days; i++)
        {
            var d = seriesStartUtc.Date.AddDays(i);
            var row = receivedPerDayRaw.FirstOrDefault(x => x.Day == d);
            receivedPerDay.Add(new DateValuePointDto
            {
                Date = d.ToString("yyyy-MM-dd"),
                Value = row?.Qty ?? 0m
            });
        }

        // ---------------- A2) On-hand total per day (StockMoves) ----------------
        // daily net within range
        var dailyNet = await context.StockMoves.AsNoTracking()
            .Join(context.StockMoveTypes.AsNoTracking(),
                m => m.MoveTypeId,
                t => t.Id,
                (m, t) => new { m.MoveDate, m.Quantity, t.Direction })
            .Where(x => x.MoveDate >= seriesStartUtc && x.MoveDate < endUtc)
            .GroupBy(x => x.MoveDate.Date)
            .Select(g => new
            {
                Day = g.Key,
                Net = g.Sum(x =>
                    x.Direction == "IN" ? x.Quantity :
                    x.Direction == "OUT" ? -x.Quantity :
                    0m
                )
            })
            .ToListAsync(ct);

        // baseline on-hand before the series range
        var baseOnHand = await context.StockMoves.AsNoTracking()
            .Join(context.StockMoveTypes.AsNoTracking(),
                m => m.MoveTypeId,
                t => t.Id,
                (m, t) => new { m.MoveDate, m.Quantity, t.Direction })
            .Where(x => x.MoveDate < seriesStartUtc)
            .SumAsync(x =>
                x.Direction == "IN" ? x.Quantity :
                x.Direction == "OUT" ? -x.Quantity :
                0m, ct);

        var onHandPerDay = new List<DateValuePointDto>(days);
        decimal running = baseOnHand;
        for (var i = 0; i < days; i++)
        {
            var d = seriesStartUtc.Date.AddDays(i);
            var net = dailyNet.FirstOrDefault(x => x.Day == d)?.Net ?? 0m;
            running += net;
            onHandPerDay.Add(new DateValuePointDto
            {
                Date = d.ToString("yyyy-MM-dd"),
                Value = running
            });
        }

        // ---------------- B1) Top 10 customers by ordered quantity ----------------
        var custAgg = await context.SalesOrderLines.AsNoTracking()
            .Join(context.SalesOrders.AsNoTracking(),
                l => l.OrderId,
                o => o.Id,
                (l, o) => new { l.Quantity, o.CustomerId, o.OrderDate, o.Status })
            .Where(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] { "CONFIRMED", "COMPLETED" }.Contains(x.Status))
            .GroupBy(x => x.CustomerId)
            .Select(g => new { CustomerId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Qty)
            .Take(topCustomers)
            .ToListAsync(ct);

        var custIds = custAgg.Select(x => x.CustomerId).Distinct().ToList();
        var custMap = await context.Customers.AsNoTracking()
            .Where(x => custIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(ct);

        var topCustomersByQty = custAgg.Select(x =>
        {
            var c = custMap.FirstOrDefault(m => m.Id == x.CustomerId);
            var (en, th) = GetLabels(c?.Name, x.CustomerId);
            return new TopCustomerQtyDto
            {
                CustomerId = x.CustomerId,
                CustomerName = (lang == "en" ? en : th),
                CustomerNameEn = en,
                CustomerNameTh = th,
                Quantity = x.Qty
            };
        }).ToList();

        // ---------------- B2) Low stock top 10 (closest to reorder) ----------------
        var currentStocks = await context.StockMoves.AsNoTracking()
            .Join(context.StockMoveTypes.AsNoTracking(),
                m => m.MoveTypeId,
                t => t.Id,
                (m, t) => new { m.ProductSkuId, m.UomId, m.Quantity, t.Direction })
            .GroupBy(x => new { x.ProductSkuId, x.UomId })
            .Select(g => new
            {
                g.Key.ProductSkuId,
                g.Key.UomId,
                Qty = g.Sum(x =>
                    x.Direction == "IN" ? x.Quantity :
                    x.Direction == "OUT" ? -x.Quantity :
                    0m
                )
            })
            .ToListAsync(ct);

        var skuIds = currentStocks.Select(x => x.ProductSkuId).Distinct().ToList();
        var uomIds = currentStocks.Select(x => x.UomId).Distinct().ToList();

        var skuMap = await context.ProductSkus.AsNoTracking()
            .Where(x => skuIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name, x.ReorderPoint })
            .ToListAsync(ct);

        var uomMap = await context.UOMs.AsNoTracking()
            .Where(x => uomIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(ct);

        var lowStockTop = currentStocks
            .Select(x =>
            {
                var sku = skuMap.FirstOrDefault(s => s.Id == x.ProductSkuId);
                var uom = uomMap.FirstOrDefault(u => u.Id == x.UomId);
                var (pEn, pTh) = GetLabels(sku?.Name, x.ProductSkuId);
                var (uEn, uTh) = GetLabels(uom?.Name, x.UomId);
                var rp = sku?.ReorderPoint;
                var gap = (rp ?? 0m) - x.Qty;

                return new LowStockItemDto
                {
                    ProductSkuId = x.ProductSkuId,
                    ProductName = (lang == "en" ? pEn : pTh),
                    ProductNameEn = pEn,
                    ProductNameTh = pTh,
                    UomId = x.UomId,
                    UomName = (lang == "en" ? uEn : uTh),
                    UomNameEn = uEn,
                    UomNameTh = uTh,
                    CurrentStock = x.Qty,
                    ReorderPoint = rp ?? 0m,
                    Gap = gap
                };
            })
            .Where(x => x.ReorderPoint > 0m && x.Gap > 0m)
            .OrderByDescending(x => x.Gap)
            .Take(topLowStock)
            .ToList();

        // ---------------- C1) Order qty by category ----------------
        // NOTE: There is no explicit "category" column in the current schema.
        // We use product_skus.product_type as "หมวดหมู่" (you can replace with your real category field later).
        var salesQtyByCategoryRaw = await context.SalesOrderLines.AsNoTracking()
            .Join(context.SalesOrders.AsNoTracking(),
                l => l.OrderId,
                o => o.Id,
                (l, o) => new { l.ProductSkuId, l.Quantity, o.OrderDate, o.Status })
            .Where(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] { "CONFIRMED", "COMPLETED" }.Contains(x.Status))
            .Join(context.ProductSkus.AsNoTracking(),
                x => x.ProductSkuId,
                s => s.Id,
                (x, s) => new { x.Quantity, Category = s.ProductType })
            .GroupBy(x => x.Category)
            .Select(g => new { Key = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Quantity)
            .ToListAsync(ct);

        var salesQtyByCategory = salesQtyByCategoryRaw
            .Select(x => {
                var (en, th) = GetTrLabels(x.Key ?? "UNKNOWN");
                return new LabelQtyDto { 
                    Label = (lang == "en" ? en : th), 
                    LabelEn = en, 
                    LabelTh = th, 
                    Quantity = x.Quantity 
                };
            })
            .ToList();

        // ---------------- C2) Sales qty share by customer (Top 5 + Others) ----------------
        var custAggAll = await context.SalesOrderLines.AsNoTracking()
            .Join(context.SalesOrders.AsNoTracking(),
                l => l.OrderId,
                o => o.Id,
                (l, o) => new { l.Quantity, o.CustomerId, o.OrderDate, o.Status })
            .Where(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] { "CONFIRMED", "COMPLETED" }.Contains(x.Status))
            .GroupBy(x => x.CustomerId)
            .Select(g => new { CustomerId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Qty)
            .ToListAsync(ct);

        var custTop5 = custAggAll.Take(topPie).ToList();
        var custOthersQty = custAggAll.Skip(topPie).Sum(x => x.Qty);

        var custTop5Ids = custTop5.Select(x => x.CustomerId).ToList();
        var custTop5Map = await context.Customers.AsNoTracking()
            .Where(x => custTop5Ids.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(ct);

        var salesQtyShareByCustomer = custTop5.Select(x =>
        {
            var c = custTop5Map.FirstOrDefault(m => m.Id == x.CustomerId);
            var (en, th) = GetLabels(c?.Name, x.CustomerId);
            return new LabelQtyDto
            {
                Label = (lang == "en" ? en : th),
                LabelEn = en,
                LabelTh = th,
                Quantity = x.Qty
            };
        }).ToList();

        if (custOthersQty > 0m)
        {
            var (en, th) = GetTrLabels("Others");
            salesQtyShareByCustomer.Add(new LabelQtyDto 
            { 
                Label = (lang == "en" ? en : th),
                LabelEn = en,
                LabelTh = th,
                Quantity = custOthersQty 
            });
        }

        // ---------------- C3) Purchase qty share by supplier (Top 5 + Others) ----------------
        var supAggAll = await context.PurchaseOrderLines.AsNoTracking()
            .Join(context.PurchaseOrders.AsNoTracking(),
                l => l.PurchaseOrderId,
                o => o.Id,
                (l, o) => new { l.Quantity, o.SupplierId, o.OrderDate, o.Status })
            .Where(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] { "PRINTED", "CONFIRMED" }.Contains(x.Status))
            .GroupBy(x => x.SupplierId)
            .Select(g => new { SupplierId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Qty)
            .ToListAsync(ct);

        var supTop5 = supAggAll.Take(topPie).ToList();
        var supOthersQty = supAggAll.Skip(topPie).Sum(x => x.Qty);

        var supTop5Ids = supTop5.Select(x => x.SupplierId).ToList();
        var supTop5Map = await context.Suppliers.AsNoTracking()
            .Where(x => supTop5Ids.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(ct);

        var purchaseQtyShareBySupplier = supTop5.Select(x =>
        {
            var s = supTop5Map.FirstOrDefault(m => m.Id == x.SupplierId);
            var (en, th) = GetLabels(s?.Name, x.SupplierId);
            return new LabelQtyDto
            {
                Label = (lang == "en" ? en : th),
                LabelEn = en,
                LabelTh = th,
                Quantity = x.Qty
            };
        }).ToList();

        if (supOthersQty > 0m)
        {
            var (en, th) = GetTrLabels("Others");
            purchaseQtyShareBySupplier.Add(new LabelQtyDto 
            { 
                Label = (lang == "en" ? en : th),
                LabelEn = en,
                LabelTh = th,
                Quantity = supOthersQty 
            });
        }

        // ---------------- D1) Stock value: Low stock vs Normal ----------------
        // 1) build cost map from confirmed purchase orders within window
        var polCostAgg = await context.PurchaseOrderLines.AsNoTracking()
            .Join(context.PurchaseOrders.AsNoTracking(),
                l => l.PurchaseOrderId,
                o => o.Id,
                (l, o) => new { l.ProductSkuId, l.UomId, l.Quantity, l.UnitCost, l.LineCost, o.OrderDate, o.Status })
            .Where(x => x.OrderDate >= costStartUtc && x.OrderDate < endUtc && x.Status == "CONFIRMED")
            .Where(x => x.UomId != null)
            .GroupBy(x => new { x.ProductSkuId, UomId = x.UomId! })
            .Select(g => new
            {
                g.Key.ProductSkuId,
                g.Key.UomId,
                Qty = g.Sum(x => x.Quantity),
                CostSum = g.Sum(x =>
                    x.UnitCost.HasValue ? (x.Quantity * x.UnitCost.Value) :
                    (x.LineCost.HasValue && x.Quantity != 0m) ? x.LineCost.Value :
                    0m
                )
            })
            .ToListAsync(ct);

        var costMap = polCostAgg
            .Where(x => x.Qty > 0m && x.CostSum > 0m)
            .ToDictionary(
                x => (x.ProductSkuId, x.UomId),
                x => x.CostSum / x.Qty
            );

        // 2) compute stock value per SKU-UOM then group
        decimal lowValue = 0m;
        decimal normalValue = 0m;

        foreach (var st in currentStocks)
        {
            var sku = skuMap.FirstOrDefault(s => s.Id == st.ProductSkuId);
            var rp = sku?.ReorderPoint;

            var avgCost = costMap.TryGetValue((st.ProductSkuId, st.UomId), out var c) ? c : 0m;
            var value = st.Qty * avgCost;

            var isLow = (rp.HasValue && rp.Value > 0m && st.Qty <= rp.Value);
            if (isLow) lowValue += value;
            else normalValue += value;
        }

        var stockValueLowVsNormal = new List<LabelValueDto>();
        {
            var (len, lth) = GetTrLabels("Low Stock");
            stockValueLowVsNormal.Add(new LabelValueDto { Label = (lang=="en"?len:lth), LabelEn = len, LabelTh = lth, Value = lowValue });
            
            var (nen, nth) = GetTrLabels("Normal");
            stockValueLowVsNormal.Add(new LabelValueDto { Label = (lang=="en"?nen:nth), LabelEn = nen, LabelTh = nth, Value = normalValue });
        }

        // ---------------- D2) Received today breakdown (StockLots) ----------------
        var todayLots = await context.StockLots.AsNoTracking()
            .Where(x => x.ReceivedDate >= startUtc && x.ReceivedDate < endUtc)
            .Select(x => new { x.WarehouseId, x.ProductSkuId, x.Quantity })
            .ToListAsync(ct);

        // By warehouse
        var whIds = todayLots.Where(x => x.WarehouseId != null).Select(x => x.WarehouseId!).Distinct().ToList();
        var whMap = await context.Warehouses.AsNoTracking()
            .Where(x => whIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(ct);

        var byWarehouse = todayLots
            .GroupBy(x => x.WarehouseId ?? "UNKNOWN")
            .Select(g =>
            {
                var wh = whMap.FirstOrDefault(w => w.Id == g.Key);
                var (en, th) = (wh == null) ? GetTrLabels(g.Key) : GetLabels(wh.Name, g.Key);
                return new LabelQtyDto
                {
                    Label = (lang == "en" ? en : th),
                    LabelEn = en,
                    LabelTh = th,
                    Quantity = g.Sum(x => x.Quantity)
                };
            })
            .OrderByDescending(x => x.Quantity)
            .ToList();

        // By category (product_type)
        var todaySkuIds = todayLots.Select(x => x.ProductSkuId).Distinct().ToList();
        var todaySkuTypes = await context.ProductSkus.AsNoTracking()
            .Where(x => todaySkuIds.Contains(x.Id))
            .Select(x => new { x.Id, x.ProductType })
            .ToListAsync(ct);

        var byCategory = todayLots
            .GroupBy(x =>
            {
                var s = todaySkuTypes.FirstOrDefault(t => t.Id == x.ProductSkuId);
                return s?.ProductType ?? "UNKNOWN";
            })
            .Select(g => new { Key = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Quantity)
            .ToList();

        var itemsByProductType = byCategory
            .Select(x => {
                var (en, th) = GetTrLabels(x.Key);
                return new LabelQtyDto { 
                    Label = (lang == "en" ? en : th), 
                    LabelEn = en, 
                    LabelTh = th, 
                    Quantity = x.Quantity 
                };
             })
            .ToList();

        // ---------------- New: Financial KPIs (Over the selected range) ----------------
        var totalIncome = await context.SalesOrders.AsNoTracking()
            .Where(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] { "CONFIRMED", "COMPLETED" }.Contains(x.Status))
            .SumAsync(x => x.TotalAmount ?? 0m, ct);

        var totalExpense = await context.PurchaseOrderLines.AsNoTracking()
            .Where(x => x.PurchaseOrder.OrderDate >= seriesStartUtc && x.PurchaseOrder.OrderDate < endUtc && new[] { "PRINTED", "CONFIRMED" }.Contains(x.PurchaseOrder.Status))
            .SumAsync(x => x.LineCost ?? (x.Quantity * (x.UnitCost ?? 0m)), ct);

        // ---------------- New: Top 5 Selling Products (by Amount) (Over the selected range) ----------------
        var topSellingRaw = await context.SalesOrderLines.AsNoTracking()
            .Join(context.SalesOrders.AsNoTracking(),
                l => l.OrderId,
                o => o.Id,
                (l, o) => new { l.ProductSkuId, l.LineTotal, o.OrderDate, o.Status })
            .Where(x => x.OrderDate >= seriesStartUtc && x.OrderDate < endUtc && new[] { "CONFIRMED", "COMPLETED" }.Contains(x.Status))
            .GroupBy(x => x.ProductSkuId)
            .Select(g => new { ProductSkuId = g.Key, Amount = g.Sum(x => x.LineTotal ?? 0m) })
            .OrderByDescending(x => x.Amount)
            .Take(5)
            .ToListAsync(ct);

        var topSellingSkuIds = topSellingRaw.Select(x => x.ProductSkuId).ToList();
        var topSellingSkuMap = await context.ProductSkus.AsNoTracking()
            .Where(x => topSellingSkuIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(ct);

        var topSellingProducts = topSellingRaw.Select(x =>
        {
            var s = topSellingSkuMap.FirstOrDefault(m => m.Id == x.ProductSkuId);
            var (en, th) = GetLabels(s?.Name, x.ProductSkuId);
            return new LabelValueDto
            {
                Label = (lang == "en" ? en : th),
                LabelEn = en,
                LabelTh = th,
                Value = x.Amount
            };
        }).ToList();

        // ---------------- Response ----------------
        return new DashboardOverviewResponse
        {
            Date = startUtc.ToString("yyyy-MM-dd"),
            Days = days,
            Kpi = new DashboardKpiDto
            {
                SalesOrdersToday = salesOrdersToday,
                PurchaseOrdersToday = purchaseOrdersToday,
                GoodsReceiptsToday = goodsReceiptsToday,
                PendingQcLines = pendingQcLines,
                DeliveryRoundsToday = deliveryRoundsToday,
                TotalIncome = totalIncome, // ✅
                TotalExpense = totalExpense // ✅
            },
            Charts = new DashboardChartsDto
            {
                ReceivedPerDay = receivedPerDay,
                OnHandPerDay = onHandPerDay,
                TopCustomersByQty = topCustomersByQty,
                LowStockTop = lowStockTop,
                TopSellingProducts = topSellingProducts, // ✅
                OrderQtyByCategory = salesQtyByCategory,
                SalesQtyShareByCustomer = salesQtyShareByCustomer,
                PurchaseQtyShareBySupplier = purchaseQtyShareBySupplier,
                StockValueLowVsNormal = stockValueLowVsNormal,
                ReceivedTodayBreakdown = new ReceivedTodayBreakdownDto
                {
                    ByWarehouse = byWarehouse,
                    ByCategory = itemsByProductType
                }
            }
        };
    }

    private static (DateTime startUtc, DateTime endUtc) BuildUtcRange(string date)
    {
        // date = yyyy-MM-dd
        var d = DateOnly.Parse(date);
        // Align with Thai Time (UTC+7) -> Start of Thai day is -7 hours in UTC
        var start = DateTime.SpecifyKind(d.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc).AddHours(-7);
        return (start, start.AddDays(1));
    }
}
