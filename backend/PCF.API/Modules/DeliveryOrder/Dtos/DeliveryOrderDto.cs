namespace PCF.API.Modules.DeliveryOrder.Dtos;

/// <summary>
/// DTO สำหรับแสดงข้อมูล Delivery Order
/// </summary>
public class DeliveryOrderDto
{
    public string Id { get; set; } = null!;
    public DateTime DeliveryDate { get; set; }
    public DateTime? PlannedTime { get; set; }
    public DateTime? ActualTime { get; set; }
    public string CustomerBranchId { get; set; } = null!;
    public string? DeliveryAddress { get; set; }
    public string? DriverId { get; set; }
    public string? VehicleNo { get; set; }
    public string Status { get; set; } = null!;
    public string? SalesOrderId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public List<DeliveryOrderLineDto> DeliveryOrderLines { get; set; } = new();
}

/// <summary>
/// DTO สำหรับแสดงข้อมูล Delivery Order Line
/// </summary>
public class DeliveryOrderLineDto
{
    public string Id { get; set; } = null!;
    public string DeliveryOrderId { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;
    public string? ProductionBatchId { get; set; }
    public decimal OrderedQuantity { get; set; }
    public decimal DeliveredQuantity { get; set; }
    public string UomId { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
}

/// <summary>
/// DTO สำหรับสร้าง Delivery Order ใหม่
/// </summary>
public class CreateDeliveryOrderDto
{
    /// <summary>
    /// วันที่ส่งสินค้า
    /// </summary>
    public DateTime DeliveryDate { get; set; }

    /// <summary>
    /// เวลาที่วางแผนส่ง (optional)
    /// </summary>
    public DateTime? PlannedTime { get; set; }

    /// <summary>
    /// Customer Branch ID - สาขาของลูกค้าที่จะส่งไป
    /// </summary>
    public string CustomerBranchId { get; set; } = null!;

    /// <summary>
    /// ที่อยู่สำหรับการจัดส่ง (optional)
    /// </summary>
    public string? DeliveryAddress { get; set; }

    /// <summary>
    /// ID คนขับ (optional)
    /// </summary>
    public string? DriverId { get; set; }

    /// <summary>
    /// หมายเลขรถ (optional)
    /// </summary>
    public string? VehicleNo { get; set; }

    /// <summary>
    /// Sales Order ID ที่เชื่อมโยง
    /// </summary>
    public string? SalesOrderId { get; set; }

    /// <summary>
    /// หมายเหตุ
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// รายการสินค้าที่จะส่ง
    /// </summary>
    public List<CreateDeliveryOrderLineDto> Lines { get; set; } = new();
}

/// <summary>
/// DTO สำหรับสร้าง Delivery Order Line
/// </summary>
public class CreateDeliveryOrderLineDto
{
    /// <summary>
    /// Product SKU ID
    /// </summary>
    public string ProductSkuId { get; set; } = null!;

    /// <summary>
    /// Production Batch ID (optional)
    /// </summary>
    public string? ProductionBatchId { get; set; }

    /// <summary>
    /// Production Order ID - สำหรับอัพเดทสถานะเป็น COMPLETED
    /// </summary>
    public string? ProductionOrderId { get; set; }

    /// <summary>
    /// Stock Lot ID ที่จะตัดสต็อก
    /// </summary>
    public string? StockLotId { get; set; }

    /// <summary>
    /// Warehouse ID ที่จะตัดสต็อก
    /// </summary>
    public string? FromWarehouseId { get; set; }

    /// <summary>
    /// จำนวนที่สั่งส่ง
    /// </summary>
    public decimal OrderedQuantity { get; set; }

    /// <summary>
    /// UOM ID
    /// </summary>
    public string UomId { get; set; } = null!;

    /// <summary>
    /// หมายเหตุ (optional)
    /// </summary>
    public string? Notes { get; set; }
}

/// <summary>
/// DTO สำหรับอัปเดต Delivery Order
/// </summary>
public class UpdateDeliveryOrderDto
{
    public DateTime? DeliveryDate { get; set; }
    public DateTime? PlannedTime { get; set; }
    public DateTime? ActualTime { get; set; }
    public string? DeliveryAddress { get; set; }
    public string? DriverId { get; set; }
    public string? VehicleNo { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// DTO สำหรับอัปเดตสถานะ Delivery Order
/// </summary>
public class UpdateDeliveryOrderStatusDto
{
    /// <summary>
    /// PENDING, PREPARING, IN_TRANSIT, DELIVERED, FAILED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;
}

/// <summary>
/// DTO สำหรับสร้าง Delivery Orders หลายสาขา (multi-branch delivery)
/// </summary>
public class CreateMultiBranchDeliveryDto
{
    /// <summary>
    /// วันที่ส่งสินค้า
    /// </summary>
    public DateTime DeliveryDate { get; set; }

    /// <summary>
    /// Sales Order ID ที่เชื่อมโยง
    /// </summary>
    public string? SalesOrderId { get; set; }

    /// <summary>
    /// หมายเหตุ
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// ปิดงานขายทันทีโดยไม่ต้องเช็คยอดส่งครบ (Close Short / Force Complete)
    /// </summary>
    public bool ForceComplete { get; set; }

    /// <summary>
    /// รายการส่งแต่ละสาขา
    /// </summary>
    public List<BranchDeliveryDto> BranchDeliveries { get; set; } = new();
}

/// <summary>
/// DTO สำหรับรายการส่งไปสาขา
/// </summary>
public class BranchDeliveryDto
{
    /// <summary>
    /// Customer Branch ID - สาขาของลูกค้าที่จะส่งไป
    /// </summary>
    public string CustomerBranchId { get; set; } = null!;

    /// <summary>
    /// ที่อยู่สำหรับการจัดส่ง (optional)
    /// </summary>
    public string? DeliveryAddress { get; set; }

    /// <summary>
    /// รายการสินค้าที่จะส่งไปสาขานี้
    /// </summary>
    public List<CreateDeliveryOrderLineDto> Lines { get; set; } = new();
}

/// <summary>
/// Response DTO สำหรับ multi-branch delivery
/// </summary>
public class MultiBranchDeliveryResultDto
{
    /// <summary>
    /// จำนวน Delivery Order ที่สร้างสำเร็จ
    /// </summary>
    public int CreatedCount { get; set; }

    /// <summary>
    /// รายการ Delivery Order ที่สร้าง
    /// </summary>
    public List<DeliveryOrderDto> DeliveryOrders { get; set; } = new();

    /// <summary>
    /// SalesOrder ถูกอัพเดทเป็น COMPLETED หรือไม่
    /// </summary>
    public bool SalesOrderCompleted { get; set; }

    /// <summary>
    /// รายการ Production Order IDs ที่ถูกอัพเดทเป็น COMPLETED
    /// </summary>
    public List<string> CompletedProductionOrderIds { get; set; } = new();

    /// <summary>
    /// รายการ Stock Move IDs ที่สร้าง
    /// </summary>
    public List<string> StockMoveIds { get; set; } = new();
}
