namespace PCF.API.Modules.Purchase.Dtos;

public class PurchaseCreateDto
{
    // FK ไปตาราง purchase_order
    public string PoId { get; set; } = null!;

    // FK ไปตาราง product
    public string ProductId { get; set; } = null!;

    // FK ไปตาราง uom
    public string UomId { get; set; } = null!;

    public decimal Qty { get; set; }
    public decimal UnitCost { get; set; }

    // สถานะ active ของสินค้า
    public bool Active { get; set; }
}
