namespace PCF.API.Modules.Production.Dtos;

/// <summary>
/// DTO สำหรับแสดงข้อมูล Production Order
/// </summary>
public class ProductionOrderDto
{
    public string Id { get; set; } = null!;
    public string OrderId { get; set; } = null!;
    public string ProductionLineId { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;
    public string? BomId { get; set; }
    public decimal TargetQuantity { get; set; }
    public string UomId { get; set; } = null!;
    public DateTime ProductionDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>
/// DTO สำหรับสร้าง Production Order ใหม่
/// </summary>
public class CreateProductionOrderDto
{
    /// <summary>
    /// Sales Order ID
    /// </summary>
    public string OrderId { get; set; } = null!;
    
    /// <summary>
    /// Production Line ID
    /// </summary>
    public string ProductionLineId { get; set; } = null!;
    
    /// <summary>
    /// Product SKU ID
    /// </summary>
    public string ProductSkuId { get; set; } = null!;
    
    /// <summary>
    /// BOM ID (optional)
    /// </summary>
    public string? BomId { get; set; }
    
    /// <summary>
    /// จำนวนเป้าหมายที่ต้องผลิต
    /// </summary>
    public decimal TargetQuantity { get; set; }
    
    /// <summary>
    /// UOM ID
    /// </summary>
    public string UomId { get; set; } = null!;
    
    /// <summary>
    /// วันที่ผลิต
    /// </summary>
    public DateTime ProductionDate { get; set; }
    
    /// <summary>
    /// วันครบกำหนด (optional)
    /// </summary>
    public DateTime? DueDate { get; set; }
    
    /// <summary>
    /// หมายเหตุ
    /// </summary>
    public string? Notes { get; set; }
}

/// <summary>
/// DTO สำหรับอัปเดต Production Order
/// </summary>
public class UpdateProductionOrderDto
{
    public string? BomId { get; set; }
    public decimal? TargetQuantity { get; set; }
    public string? UomId { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// DTO สำหรับอัปเดตสถานะ Production Order
/// </summary>
public class UpdateProductionOrderStatusDto
{
    /// <summary>
    /// OPEN, IN_PROGRESS, COMPLETED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;
}
