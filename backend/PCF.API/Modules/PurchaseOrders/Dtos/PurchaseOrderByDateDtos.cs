using PCF.API.Models;

namespace PCF.API.Modules.PurchaseOrders.Dtos;

public class PurchaseOrderByDateResponseDto
{
    /// <summary>
    /// "purchase_orders" | "sales_orders" | "none"
    /// </summary>
    public string Source { get; set; } = "none";

    public DateTime Date { get; set; }

    public List<PurchaseOrderHeaderDto> PurchaseOrders { get; set; } = new();
}

public class PurchaseOrderHeaderDto
{
    public string? PurchaseOrderId { get; set; }
    public string? PurchaseOrderNo { get; set; }  // ถ้าในระบบคุณใช้เลขที่ PO แยกจาก Id ค่อย map เพิ่ม
    public DateTime OrderDate { get; set; }

    public List<PurchaseOrderLineDto> Lines { get; set; } = new();
}

public class PurchaseOrderLineDto
{
    public string? PurchaseOrderLineId { get; set; }

    public string ProductSkuId { get; set; } = null!;
    public string? ProductSkuCode { get; set; }
    public MultiLangString? ProductName { get; set; }

    public decimal Quantity { get; set; }

    public string? UomId { get; set; }
    public string? UomCode { get; set; }
    public MultiLangString? UomName { get; set; }

    /// <summary>
    /// รายการหน่วยที่รองรับของ SKU (จาก product_sku_uoms)
    /// </summary>
    public List<ProductSkuUomDto> AvailableUoms { get; set; } = new();
}

public class ProductSkuUomDto
{
    public string Id { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;

    public string UomId { get; set; } = null!;
    public string? UomCode { get; set; }
    public MultiLangString? UomName { get; set; }

    public decimal RatioToBase { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool? IsBaseUom { get; set; }
}
