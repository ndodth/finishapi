namespace PCF.API.Modules.PurchaseOrders.Dtos;

public class CreatePurchaseOrderDto
{
    public required string SupplierId { get; set; }
    public string? WarehouseId { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public string OrderType { get; set; } = "RAW_MATERIAL";
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public List<CreatePurchaseOrderLineDto> Lines { get; set; } = new();
}

public class CreatePurchaseOrderLineDto
{
    public required string ProductSkuId { get; set; }
    public decimal Quantity { get; set; }
    public required string UomId { get; set; }
    public decimal UnitCost { get; set; }
    public decimal? DiscountPercent { get; set; }
    public decimal? DiscountAmount { get; set; }
    public string? Notes { get; set; }
}

public class UpdatePurchaseOrderDto
{
    public DateTime? ExpectedDeliveryDate { get; set; }
    public string? OrderType { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public string? Status { get; set; }
    public List<UpdatePurchaseOrderLineDto>? Lines { get; set; }
}

public class UpdatePurchaseOrderLineDto
{
    public string? Id { get; set; }
    public required string ProductSkuId { get; set; }
    public decimal Quantity { get; set; }
    public required string UomId { get; set; }
    public decimal UnitCost { get; set; }
    public decimal? DiscountPercent { get; set; }
    public decimal? DiscountAmount { get; set; }
    public string? Notes { get; set; }
    public bool IsDeleted { get; set; }
}

public class PurchaseOrderDetailDto
{
    public required string Id { get; set; }
    public required string SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public string OrderType { get; set; } = "RAW_MATERIAL";
    public required string Status { get; set; }
    public decimal? TotalAmount { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public List<PurchaseOrderLineDetailDto> Lines { get; set; } = new();
}

public class PurchaseOrderLineDetailDto
{
    public required string Id { get; set; }
    public required string ProductSkuId { get; set; }
    public string? SkuCode { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    public required string UomId { get; set; }
    public string? UomCode { get; set; }
    public decimal? UnitCost { get; set; }
    public decimal? DiscountPercent { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? LineCost { get; set; }
    public string? Notes { get; set; }
}

public class PurchaseOrderListItemDto
{
    public required string Id { get; set; }
    public required string SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public required string Status { get; set; }
    public decimal? TotalAmount { get; set; }
    public int LineCount { get; set; }
    public decimal TotalOrderedQty { get; set; }
    public decimal TotalReceivedQty { get; set; }
}

public class PurchaseOrderListResponseDto
{
    public List<PurchaseOrderListItemDto> Items { get; set; } = new();
    public int Page { get; set; }
    public int Limit { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
}
