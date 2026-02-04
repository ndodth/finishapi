using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.Receiving.Dtos;

namespace PCF.API.Modules.Receiving.Services;

public class ReceivingService : IReceivingService
{
    private readonly PCFDbContext _db;

    public ReceivingService(PCFDbContext db)
    {
        _db = db;
    }

    public async Task<List<DailyReceivingRowDto>> GetDailyReceivingSummaryAsync(DailyReceivingFilterDto filter)
    {
        // 1) เตรียมช่วงวันที่
        var fromDate = filter.FromDate?.Date;
        var toDate = filter.ToDate?.Date;

        if (fromDate == null && toDate == null)
        {
            // ถ้าไม่ส่งอะไรเลย -> ใช้วันนี้ (UTC)
            var today = DateTime.UtcNow.Date;
            fromDate = today;
            toDate = today;
        }
        else
        {
            // ถ้าส่งอย่างใดอย่างหนึ่ง ให้ fill อีกตัว
            if (fromDate == null && toDate != null)
                fromDate = toDate.Value.Date;

            if (toDate == null && fromDate != null)
                toDate = fromDate.Value.Date;
        }

        // 2) สร้าง query join purchase_orders + purchase_order_lines + product_skus + uoms
        var query =
            from po in _db.PurchaseOrders.AsNoTracking()
            join line in _db.PurchaseOrderLines.AsNoTracking()
                on po.Id equals line.PurchaseOrderId
            join sku in _db.ProductSkus.AsNoTracking()
                on line.ProductSkuId equals sku.Id
            join uom in _db.UOMs.AsNoTracking()
                on line.UomId equals uom.Id into uomLeft
            from uom in uomLeft.DefaultIfEmpty()

            where po.OrderDate.Date >= fromDate!.Value
               && po.OrderDate.Date <= toDate!.Value

            select new
            {
                po.OrderDate,
                po.SupplierId,
                po.WarehouseId,
                po.Status,
                line.ProductSkuId,
                line.Quantity,
                line.UomId,
                SkuCode = sku.SkuCode,
                // ตัด MultiLang ออก ไม่ให้ไปยุ่งกับ JSON ใน DB
                // ProductNameTh = sku.Name.Th ?? string.Empty,
                // ProductNameEn = sku.Name.En ?? string.Empty,

                UomCode = uom != null ? uom.Code : string.Empty,
                // ❌ ตรงนี้แหละที่ทำให้ postgres พยายาม parse json
                // UomName = uom != null ? uom.Name : string.Empty,
            };

        // 3) Filter ตาม Supplier / Warehouse / Status ถ้ามีส่งมา
        if (!string.IsNullOrWhiteSpace(filter.SupplierId))
        {
            query = query.Where(x => x.SupplierId == filter.SupplierId);
        }

        if (!string.IsNullOrWhiteSpace(filter.WarehouseId))
        {
            query = query.Where(x => x.WarehouseId == filter.WarehouseId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(x => x.Status == filter.Status);
        }

        // 4) Group ตาม วัน + SKU + UOM แล้ว sum quantity
        var grouped = await query
            .GroupBy(x => new
            {
                Date = x.OrderDate.Date,
                x.ProductSkuId,
                x.SkuCode,
                // x.ProductNameTh,
                // x.ProductNameEn,
                x.UomId,
                x.UomCode,
                // x.UomName    // ไม่ใช้แล้ว
            })
            .Select(g => new DailyReceivingRowDto
            {
                OrderDate = g.Key.Date,
                ProductSkuId = g.Key.ProductSkuId,
                SkuCode = g.Key.SkuCode,
                // ProductNameTh = g.Key.ProductNameTh,
                // ProductNameEn = g.Key.ProductNameEn,
                UomId = g.Key.UomId ?? string.Empty,
                UomCode = g.Key.UomCode,

                // ตรงนี้ให้เป็นค่าว่างไปก่อน (ยังไม่ผูกกับ uom.Name)
                UomName = string.Empty,

                TotalQuantity = g.Sum(x => x.Quantity)
            })
            .OrderBy(x => x.OrderDate)
            .ThenBy(x => x.SkuCode)
            .ToListAsync();

        return grouped;
    }
}
