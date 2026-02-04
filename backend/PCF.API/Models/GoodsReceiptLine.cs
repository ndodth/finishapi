using System;

namespace PCF.API.Models;

/// <summary>
/// รายการสินค้าที่รับในแต่ละใบรับ
/// </summary>
public class GoodsReceiptLine
{
    public string Id { get; set; } = null!;

    public string ReceiptId { get; set; } = null!;

    public string? PoLineId { get; set; }

    public string ProductSkuId { get; set; } = null!;

    public decimal ReceivedQuantity { get; set; }

    public string? UomId { get; set; }

    public string? LotNo { get; set; }

    public DateTime? ManufactureDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public string? StockLotId { get; set; }

    /// <summary>
    /// PENDING, PASSED, FAILED
    /// </summary>
    public string? QualityStatus { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    // public DateTime UpdatedAt { get; set; }

    // public string? UpdatedBy { get; set; }

    // Navigation properties
    public virtual PurchaseOrderLine? PoLine { get; set; }

    public virtual GoodsReceipt Receipt { get; set; } = null!;
}
