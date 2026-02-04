using System;
using System.Collections.Generic;
using PCF.API.Models;

namespace PCF.API.Modules.GoodsReceipts.Dtos;

public class GoodsReceiptDto
{
    public string Id { get; set; } = null!;
    public string? PurchaseOrderId { get; set; }
    public string? WarehouseId { get; set; }
    public DateTime ReceiptDate { get; set; }

    public string? InvoiceNo { get; set; }
    public string? DeliveryNoteNo { get; set; }

    public string Status { get; set; } = null!;
    public string? ReceivedBy { get; set; }
    public string? Notes { get; set; }

    public List<GoodsReceiptLineDto> Lines { get; set; } = new();
}

public class GoodsReceiptLineDto
{
    public string Id { get; set; } = null!;
    public string ReceiptId { get; set; } = null!;
    public string? PoLineId { get; set; }

    public string ProductSkuId { get; set; } = null!;
    public decimal ReceivedQuantity { get; set; }
    public string? UomId { get; set; }

    // ✅ เพิ่ม 3 ฟิลด์นี้
    public decimal OrderedQuantity { get; set; }          // จาก purchase_order_lines.quantity
    public MultiLangString ProductName { get; set; } = new(); // จาก product_skus.name
    public MultiLangString UomName { get; set; } = new();     // จาก uoms.name

    public string? LotNo { get; set; }
    public DateTime? ManufactureDate { get; set; }
    public DateTime? ExpiryDate { get; set; }

    public string? StockLotId { get; set; }
    public string? QualityStatus { get; set; }
    public string? Notes { get; set; }
    public decimal RequiredQuantity { get; set; }     // required จาก BOM + scrap (base UOM)
    public decimal CurrentStock { get; set; }         // stock ที่ใช้คำนวณใน suggestions
    public decimal SuggestedQuantity { get; set; }    // max(0, required - stock)
    public decimal PackCount { get; set; }            // จำนวน pack ที่ต้องผลิต (ไม่มีหน่วย)
}
