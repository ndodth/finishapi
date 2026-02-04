namespace PCF.API.Modules.SalesOrder.Dtos;
public class ConfirmSalesOrderRequest
{
    /// <summary>
    /// อนุญาตให้ Confirm SO แม้บาง product จะไม่มี supplier
    /// </summary>
    public bool AllowMissingSuppliers { get; set; } = false;
}
public class SalesOrderConfirmResponse
{
    public string SalesOrderId { get; set; } = null!;
    public string NewStatus { get; set; } = null!;
    public int CreatedPurchaseOrderCount { get; set; }
    public List<CreatedPurchaseOrderDto> PurchaseOrders { get; set; } = new();
    public List<string> Warnings { get; set; } = new(); // ✅ แจ้งเตือน
    public List<string> SkippedMaterials { get; set; } = new(); // ✅ material_id ที่ข้าม
}

public class CreatedPurchaseOrderDto
{
    public string PurchaseOrderId { get; set; } = null!;
    public string SupplierId { get; set; } = null!;
    public string ProductType { get; set; } = null!;
    public string OrderType { get; set; } = null!;
    public int LineCount { get; set; }
}
