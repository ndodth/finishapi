namespace PCF.API.Modules.SalesOrder.Dtos;

public class ConfirmSalesToPurchaseRequestDto
{
    /// <summary>
    /// ระบุ Sales Orders ที่ต้องการ confirm (เช่น "SO-2025121200006")
    /// </summary>
    public List<string> SalesOrderIds { get; set; } = new();

    /// <summary>
    /// ✅ NEW: User toggle validation to include reject stock per SKU
    /// </summary>
    public string[]? IncludeRejectForSkus { get; set; }
}

public class ConfirmSalesToPurchaseResponseDto
{
    /// <summary>none | already_confirmed | confirmed_sales_only | confirmed_and_created_po | missing_suppliers | stock_sufficient</summary>
    public string Result { get; set; } = "none";

    public int SalesOrdersFound { get; set; }
    public int SalesOrdersConfirmed { get; set; }

    public bool PurchaseOrdersAlreadyExist { get; set; }
    public int PurchaseOrdersCreated { get; set; }
    public int PurchaseOrderLinesCreated { get; set; }

    public List<string> PurchaseOrderIds { get; set; } = new();

    public string? Message { get; set; }
    
    /// <summary>
    /// รายการวัตถุดิบที่ยังไม่มี Supplier (ถ้ามี)
    /// </summary>
    public List<MissingSupplierMaterialDto>? MissingSuppliers { get; set; }
    
    /// <summary>
    /// ✅ NEW: ถ้า Stock พอสำหรับทุก Finished Good (รวม Reject ด้วย) = true
    /// </summary>
    public bool IsStockSufficient { get; set; }
    
    /// <summary>
    /// ✅ NEW: รายละเอียด Stock แต่ละ Finished Good
    /// </summary>
    public List<FinishedGoodStockCheckDto>? FinishedGoodsStockCheck { get; set; }
}

/// <summary>
/// ✅ NEW: DTO สำหรับแสดงสถานะ Stock ของ Finished Good
/// </summary>
public class FinishedGoodStockCheckDto
{
    public string ProductSkuId { get; set; } = "";
    public string? ProductSkuCode { get; set; }
    public string? ProductName { get; set; }
    public decimal RequiredQty { get; set; }
    public decimal AvailableStock { get; set; }
    public decimal RejectStock { get; set; }
    public decimal Shortage { get; set; }  // max(0, Required - Available - Reject)
    public decimal IncomingStock { get; set; } // Quantity from Confirmed POs
    public bool IsSufficient { get; set; } // Available + Reject >= Required
}

public class MissingSupplierMaterialDto
{
    public string MaterialId { get; set; } = "";
    public string SkuCode { get; set; } = "";
    public string NameTh { get; set; } = "";
    public string NameEn { get; set; } = "";
    public decimal RequiredQuantity { get; set; }
    public string? UomId { get; set; }
}
