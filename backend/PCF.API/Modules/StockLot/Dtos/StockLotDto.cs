namespace PCF.API.Modules.StockLot.Dtos;

using System.ComponentModel.DataAnnotations;

public class StockLotDto
{
    public string Id { get; set; } = string.Empty;
    public string ProductSkuId { get; set; } = string.Empty;
    public string? WarehouseId { get; set; }
    public decimal Quantity { get; set; }
    public string UomId { get; set; } = string.Empty;
    public DateTime ReceivedDate { get; set; }
    public DateTime? ManufactureDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public decimal? UnitCost { get; set; }
    public string? SourceType { get; set; }
    public string? ProductionBatchId { get; set; }
    public bool? IsReject { get; set; }
    public string? RejectStockId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation properties
    public ProductSkuDto? ProductSku { get; set; }
    public WarehouseDto? Warehouse { get; set; }
    public UomDto? Uom { get; set; }
}

public class CreateStockLotRequest
{
    public string ProductSkuId { get; set; } = string.Empty;
    public string? WarehouseId { get; set; }
    public decimal Quantity { get; set; }
    public string UomId { get; set; } = string.Empty;
    public DateTime? ReceivedDate { get; set; }
    public DateTime? ManufactureDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public decimal? UnitCost { get; set; }
    public string? SourceType { get; set; } = "GOODS_RECEIPT";
    public string? ProductionBatchId { get; set; }
    public bool? IsReject { get; set; } = false;
    public string? RejectStockId { get; set; }
    public string Status { get; set; } = "AVAILABLE";
    public string? CreatedBy { get; set; }
}

public class UpdateStockLotRequest
{
    public decimal? Quantity { get; set; }
    public DateTime? ManufactureDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public decimal? UnitCost { get; set; }
    public string? Status { get; set; }
    public string? UpdatedBy { get; set; }
}

public class AvailableStockDto
{
    public string ProductSkuId { get; set; } = string.Empty;
    public string? WarehouseId { get; set; }
    public decimal TotalQuantity { get; set; }
    public string UomId { get; set; } = string.Empty;
    public int LotCount { get; set; }
    public DateTime? OldestLotDate { get; set; }
    public DateTime? NearestExpiryDate { get; set; }
}

// Simple DTOs for navigation properties
public class ProductSkuDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
}

public class WarehouseDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class UomDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class StockLotUpsertRequest
{
    [Required]
    public string ProductSkuId { get; set; } = null!;

    // อนุญาตให้ null ได้ตาม schema (warehouse_id varchar(64))
    public string? WarehouseId { get; set; }

    [Required]
    public decimal Quantity { get; set; }

    [Required]
    public string UomId { get; set; } = null!;

    // ใช้เป็น key ในการหา record (ตามโจทย์)
    [Required]
    public DateTime ReceivedDate { get; set; }

    public DateTime? ManufactureDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public decimal? UnitCost { get; set; }
    public string? SourceType { get; set; }
    public string? ProductionBatchId { get; set; }
    public bool? IsReject { get; set; }
    public string? RejectStockId { get; set; }

    [Required]
    public string Status { get; set; } = "AVAILABLE";

    // ให้ส่งมาเพื่อ audit
    [Required]
    public string CreatedBy { get; set; } = null!;

    public string? UpdatedBy { get; set; }
}

public class StockLotUpsertResponse
{
    public bool Success { get; set; }
    public string Action { get; set; } = ""; // "created" | "updated"
    public string Id { get; set; } = "";
}

public class PoReceivedSummaryRowDto
{
    public string PurchaseOrderId { get; set; } = string.Empty;
    public string PurchaseOrderNo { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }

    public string? SupplierId { get; set; }
    public string? SupplierName { get; set; }

    public string? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }

    public string PurchaseOrderLineId { get; set; } = string.Empty;
    public string ProductSkuId { get; set; } = string.Empty;
    public string ProductSkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;

    public string? UomId { get; set; }
    public string? UomCode { get; set; }

    public decimal OrderedQty { get; set; }

    /// <summary>
    /// ปริมาณที่ "รับเข้า" ในวันที่ receivedDate ที่ส่งมา (อิง stock_lots.received_date)
    /// </summary>
    public decimal ReceivedQtyOnDate { get; set; }

    /// <summary>
    /// ปริมาณที่รับสะสมทั้งหมดของ PO Line นี้ (ไม่จำกัดวัน)
    /// </summary>
    public decimal ReceivedQtyTotal { get; set; }

    public decimal RemainingQty { get; set; }

    public class PoReceiptDailyQtyDto
    {
        public DateTime ReceivedDate { get; set; }   // วันที่รับ (ตามเอกสารรับ หรือ lot)
        public decimal Quantity { get; set; }        // ปริมาณที่รับในวันนั้น
    }

    public class PoReceiptProductSummaryDto
    {
        public string PurchaseOrderId { get; set; } = string.Empty;
        public string PurchaseOrderNo { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }

        public string? SupplierId { get; set; }
        public string? SupplierName { get; set; }

        public string? WarehouseId { get; set; }
        public string? WarehouseName { get; set; }

        public string ProductSkuId { get; set; } = string.Empty;
        public string ProductSkuCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;

        public decimal OrderedQty { get; set; }      // ยอดสั่งรวมของ PO สำหรับสินค้านี้
        public decimal ReceivedQtyTotal { get; set; } // ยอดรับรวมทั้งหมดของ PO สำหรับสินค้านี้

        public List<PoReceiptDailyQtyDto> ReceivedByDates { get; set; } = new();
    }
}