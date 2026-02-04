namespace PCF.API.Modules.Purchase.Dtos;

public class PurchaseUpdateDto
{
    public decimal Qty { get; set; }
    public decimal UnitCost { get; set; }

    // ถ้าอยากแก้สถานะของ product ไปพร้อมกัน
    public bool Active { get; set; }
}
