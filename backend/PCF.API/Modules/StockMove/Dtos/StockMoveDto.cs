namespace PCF.API.Modules.StockMove.Dtos;

public class StockMoveDto
{
    public string Id { get; set; } = null!;
    public string MoveTypeId { get; set; } = null!;
    public string? MoveTypeCode { get; set; }
    public string? MoveTypeName { get; set; }
    public string ProductSkuId { get; set; } = null!;
    public string? ProductSkuCode { get; set; }
    public string? StockLotId { get; set; }
    public string? FromWarehouseId { get; set; }
    public string? ToWarehouseId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? UnitCost { get; set; }
    public string UomId { get; set; } = null!;
    public DateTime MoveDate { get; set; }
    public string? ReferenceType { get; set; }
    public string? ReferenceId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
}

public class CreateStockMoveDto
{
    /// <summary>
    /// รหัสประเภทการเคลื่อนไหว เช่น DELIVERY_OUT, PRODUCTION_IN
    /// </summary>
    public string MoveTypeId { get; set; } = null!;
    
    public string ProductSkuId { get; set; } = null!;
    
    public string? StockLotId { get; set; }
    
    /// <summary>
    /// คลังต้นทาง (สำหรับ OUT หรือ TRANSFER)
    /// </summary>
    public string? FromWarehouseId { get; set; }
    
    /// <summary>
    /// คลังปลายทาง (สำหรับ IN หรือ TRANSFER)
    /// </summary>
    public string? ToWarehouseId { get; set; }
    
    public decimal Quantity { get; set; }
    
    public decimal? UnitCost { get; set; }
    
    public string UomId { get; set; } = null!;
    
    public DateTime? MoveDate { get; set; }
    
    /// <summary>
    /// ประเภทเอกสารอ้างอิง: GOODS_RECEIPT, PRODUCTION, DELIVERY
    /// </summary>
    public string? ReferenceType { get; set; }
    
    /// <summary>
    /// รหัสเอกสารอ้างอิง เช่น DeliveryOrderId
    /// </summary>
    public string? ReferenceId { get; set; }
    
    public string? Notes { get; set; }
}
