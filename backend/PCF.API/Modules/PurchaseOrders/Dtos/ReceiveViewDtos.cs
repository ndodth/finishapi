using PCF.API.Models;

namespace PCF.API.Modules.PurchaseOrders.Dtos;

/// <summary>
/// Response DTO for /api/purchase-orders/receive-view
/// ใช้แสดงข้อมูล PO สำหรับหน้ารับสินค้า โดยรวม ReceivedQuantity จาก goods_receipt_lines
/// </summary>
public class ReceiveViewResponseDto
{
    public DateTime Date { get; set; }
    public List<ReceiveViewPurchaseOrderDto> PurchaseOrders { get; set; } = new();
}

public class ReceiveViewPurchaseOrderDto
{
    public string PurchaseOrderId { get; set; } = null!;
    public string? SupplierId { get; set; }
    public MultiLangString? SupplierName { get; set; }
    public string? WarehouseId { get; set; }
    public MultiLangString? WarehouseName { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Status { get; set; }

    public List<ReceiveViewLineDto> Lines { get; set; } = new();
}

public class ReceiveViewLineDto
{
    public string PoLineId { get; set; } = null!;
    public string PurchaseOrderId { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;
    public string? ProductSkuCode { get; set; }
    public MultiLangString? ProductName { get; set; }

    public string? UomId { get; set; }
    public string? UomCode { get; set; }
    public MultiLangString? UomName { get; set; }

    /// <summary>
    /// จำนวนที่สั่งซื้อ (จาก PO Line)
    /// </summary>
    public decimal OrderedQuantity { get; set; }

    /// <summary>
    /// จำนวนที่รับแล้ว (SUM จาก goods_receipt_lines)
    /// </summary>
    public decimal ReceivedQuantity { get; set; }

    public string? WarehouseId { get; set; }
    public MultiLangString? WarehouseName { get; set; }
}
