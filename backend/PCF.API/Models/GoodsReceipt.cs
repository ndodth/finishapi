using System;
using System.Collections.Generic;

namespace PCF.API.Models;

/// <summary>
/// ใบรับสินค้า/วัตถุดิบ (Goods Receipt)
/// </summary>
public class GoodsReceipt
{
    public string Id { get; set; } = null!;

    /// <summary>
    /// ใบสั่งซื้อ - สั่งซื้อวัตถุดิบและสินค้า - เป็น NULL กรณีไม่มีใบสั่งซื้อ
    /// </summary>
    public string? PurchaseOrderId { get; set; }

    public string? WarehouseId { get; set; }

    public DateTime ReceiptDate { get; set; }

    /// <summary>
    /// เอกสารอ้างอิง/ใบกํากับภาษี
    /// </summary>
    public string? InvoiceNo { get; set; }

    /// <summary>
    /// เอกสารอ้างอิง/ใบส่งสินค้า
    /// </summary>
    public string? DeliveryNoteNo { get; set; }

    /// <summary>
    /// CONFIRMED, CANCELLED, REJECTED, COMPLETED, INCOMPLETED
    /// </summary>
    public string Status { get; set; } = null!;

    /// <summary>
    /// ผู้รับสินค้า
    /// </summary>
    public string? ReceivedBy { get; set; }

    /// <summary>
    /// หมายเหตุ
    /// </summary>
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    // Navigation properties
    public virtual ICollection<GoodsReceiptLine> GoodsReceiptLines { get; set; } = new List<GoodsReceiptLine>();

    public virtual PurchaseOrder? PurchaseOrder { get; set; }

    public virtual Warehouse? Warehouse { get; set; }
}
