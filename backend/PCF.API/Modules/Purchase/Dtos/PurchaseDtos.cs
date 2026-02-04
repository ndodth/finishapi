using PCF.API.Models;

namespace PCF.API.Modules.Purchase.Dtos;

public class PurchaseDto
{
    public string Id { get; set; } = null!;
    public string PoId { get; set; } = null!;

    // จากตาราง purchase_order
    public DateTime OrderDate { get; set; }
    public DateTime? ExpectedDate { get; set; }
    public int? ExpectedRound { get; set; }
    public string Status { get; set; } = null!;

    // จาก product / uom / line
    public MultiLangString ProductName { get; set; } = null!;
    public decimal Qty { get; set; }
    public MultiLangString UomctName { get; set; } = null!;
    public decimal UnitCost { get; set; }
    public bool Active { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
