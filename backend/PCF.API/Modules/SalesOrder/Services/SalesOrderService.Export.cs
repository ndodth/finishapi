using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.SalesOrder.Dtos;
using ClosedXML.Excel;

namespace PCF.API.Modules.SalesOrder.Services;

public partial class SalesOrderService
{
    public async Task<byte[]> ExportCustomerOrderXlsxAsync(DateOnly date)
    {
        // ===== 1) ช่วงวัน (Bangkok -> UTC)
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Bangkok");

        var startLocal = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var endLocal = date.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        var start = TimeZoneInfo.ConvertTimeToUtc(startLocal, tz);
        var end = TimeZoneInfo.ConvertTimeToUtc(endLocal, tz);

        // ===== 2) โหลด Customer ที่ Active = true ทั้งหมดไว้เป็นคอลัมน์ (แม้ไม่มี order ก็ยังแสดง)
        // แนะนำให้ใช้ Code + Name กันชื่อซ้ำ และอ่านง่าย
        var customerCols = await _context.Customers.AsNoTracking()
            .Where(c => c.Active)
            .OrderBy(c => c.Name.Th ?? c.Name.En)
            .Select(c => new
            {
                c.Id,
                ColName = (c.Name.Th ?? c.Name.En ?? "").Trim()
            })
            .ToListAsync();

        // กรองชื่อว่าง (กันข้อมูลเพี้ยน)
        customerCols = customerCols
            .Where(x => !string.IsNullOrWhiteSpace(x.ColName))
            .ToList();

        // ===== 3) โหลด SO CONFIRMED ของวันนั้น + lines + customer + sku
        // ปรับ field ให้ตรง model จริงของคุณได้ (OrderDate/Status/CustomerId ฯลฯ)
        var rows = await (
            from so in _context.SalesOrders.AsNoTracking()
            join c in _context.Customers.AsNoTracking() on so.CustomerId equals c.Id
            join sol in _context.SalesOrderLines.AsNoTracking() on so.Id equals sol.OrderId
            join sku in _context.ProductSkus.AsNoTracking() on sol.ProductSkuId equals sku.Id
            where so.Status == "CONFIRMED"
                  && so.OrderDate >= start && so.OrderDate < end
            select new
            {
                CustomerId = c.Id,
                CustomerCode = c.Code,
                CustomerName = c.Name,
                ProductSkuCode = sku.Id,
                ProductName = sku.Name,
                Qty = sol.Quantity
            }
        ).ToListAsync();

        // แปลง ML เป็น string (เผื่อใช้ debug/อ่านง่าย) แต่ pivot ใช้ CustomerId จริง
        var rowsS = rows.Select(x => new
        {
            x.CustomerId,
            CustomerColName = (x.CustomerCode + " " + ML(x.CustomerName)).Trim(),
            x.ProductSkuCode,
            ProductName = ML(x.ProductName),
            Qty = x.Qty
        }).ToList();

        // ===== 4) Pivot ตามสินค้า: sku -> (customerId -> sum qty)
        var pivot = rowsS
            .GroupBy(x => new { x.ProductSkuCode, x.ProductName })
            .Select(g => new
            {
                g.Key.ProductSkuCode,
                g.Key.ProductName,
                ByCustomerId = g
                    .GroupBy(x => x.CustomerId)
                    .ToDictionary(gg => gg.Key, gg => gg.Sum(z => z.Qty))
            })
            .OrderBy(x => x.ProductSkuCode)
            .ToList();

        // ===== 5) สร้าง Excel ตามฟอร์ม
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Order");

        var shipDate = date.AddDays(1);

        // Header บน
        ws.Cell(1, 1).Value = "บริษัท เอส.โอ.อาร์.กรุ๊ป";
        ws.Range(1, 1, 1, 6).Merge().Style
            .Font.SetBold().Font.SetFontSize(14)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

        ws.Cell(1, 7).Value = "ผลิต";
        ws.Cell(1, 8).Value = ToThaiDateText(date);
        ws.Cell(2, 7).Value = "ส่ง";
        ws.Cell(2, 8).Value = ToThaiDateText(shipDate);

        ws.Range(1, 7, 1, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF176");
        ws.Range(2, 7, 2, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFD54F");
        ws.Range(1, 8, 1, 12).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFEB3B");
        ws.Range(2, 8, 2, 12).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC107");

        // Title
        int totalCols = 3 + customerCols.Count + 1; // ลำดับ+sku+name + customers + รวมสั่ง
        ws.Cell(4, 1).Value = "Order (kg)";
        ws.Range(4, 1, 4, totalCols).Merge()
          .Style.Font.SetBold().Font.SetFontSize(16)
          .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        // Table header
        int headerRow = 6;
        int col = 1;

        ws.Cell(headerRow, col++).Value = "ลำดับ";
        ws.Cell(headerRow, col++).Value = "รหัสสินค้า";
        ws.Cell(headerRow, col++).Value = "รายการสินค้า";

        // ✅ Customer columns = Active customers ทั้งหมด
        foreach (var cust in customerCols)
        {
            ws.Cell(headerRow, col++).Value = cust.ColName;
        }

        ws.Cell(headerRow, col++).Value = "รวมสั่ง";

        // Style header
        var headerRange = ws.Range(headerRow, 1, headerRow, totalCols);
        headerRange.Style
            .Font.SetBold()
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
            .Alignment.SetWrapText(true)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#E0E0E0"));

        // Data rows
        int r = headerRow + 1;
        int seq = 1;

        foreach (var item in pivot)
        {
            int c = 1;
            ws.Cell(r, c++).Value = seq++;
            ws.Cell(r, c++).Value = item.ProductSkuCode;
            ws.Cell(r, c++).Value = item.ProductName;

            decimal total = 0m;

            // ✅ เติม qty ตาม CustomerId (แม้ไม่มี ก็ 0)
            foreach (var cust in customerCols)
            {
                var qty = item.ByCustomerId.TryGetValue(cust.Id, out var v) ? v : 0m;

                ws.Cell(r, c).Value = qty;
                ws.Cell(r, c).Style.NumberFormat.Format = "0.00";

                total += qty;
                c++;
            }

            ws.Cell(r, c).Value = total;
            ws.Cell(r, c).Style.NumberFormat.Format = "0.00";
            r++;
        }

        // Column widths
        ws.Column(1).Width = 6;
        ws.Column(2).Width = 14;
        ws.Column(3).Width = 28;
        for (int i = 0; i < customerCols.Count; i++)
        {
            var name = customerCols[i].ColName ?? "";
            ws.Column(4 + i).Width = Math.Min(22, Math.Max(10, name.Length)); // กันยาวเกิน
        }
        ws.Column(4 + customerCols.Count).Width = 10;

        // Border ทั้งตาราง (กัน error InsideHorizontal/Vertical ของ ClosedXML)
        var lastRow = Math.Max(headerRow, r - 1);
        var tableRange = ws.Range(headerRow, 1, lastRow, totalCols);

        foreach (var cell in tableRange.Cells())
        {
            cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
        }

        ws.SheetView.FreezeRows(headerRow);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static string ToThaiDateText(DateOnly d)
    {
        var th = new System.Globalization.CultureInfo("th-TH");
        return d.ToDateTime(TimeOnly.MinValue).ToString("d MMMM yyyy", th); // เช่น 29 พฤศจิกายน 2568
    }

    private static string ML(MultiLangString? v)
    {
        // เลือก TH ก่อน แล้ว fallback EN
        return (v?.Th ?? v?.En ?? "").Trim();
    }
}
