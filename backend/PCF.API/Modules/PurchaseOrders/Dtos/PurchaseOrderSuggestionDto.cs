using PCF.API.Models;

namespace PCF.API.Modules.PurchaseOrders.Dtos;

/// <summary>
/// DTO สำหรับแสดง Purchase Order Suggestion
/// </summary>
public class PurchaseOrderSuggestionDto
{
    public string? PurchaseOrderId { get; set; }
    public string SupplierId { get; set; } = null!;
    public string? SupplierName { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Status { get; set; } // ✅ Added Status field
    /// <summary>
    /// ✅ SalesOrderIds ที่เป็นต้นทางของ suggestion นี้ (ใช้ track ว่า SO ไหนถูก process แล้ว)
    /// </summary>
    public List<string> SalesOrderIds { get; set; } = new();
    public List<PurchaseOrderLineSuggestionDto> Lines { get; set; } = new();
}

public class PurchaseOrderLineSuggestionDto
{
    public string PurchaseOrderLineId { get; set; } = null!;

    /// <summary>
    /// ✅ BOM ที่เป็นต้นทางของการคำนวณ requirement (ใช้ match bom_lines ให้ตรง bom_id + material_id + uom_id)
    /// - มักมีค่าในกรณี Virtual suggestions (วันที่ยังไม่มี PO DRAFT)
    /// - กรณีมี PO DRAFT อยู่แล้ว อาจเป็น null เพราะ PO line ไม่ได้ผูก bom_id โดยตรง
    /// </summary>
    public string? BomId { get; set; }
    public string ProductSkuId { get; set; } = null!;
    public string? ProductSkuCode { get; set; }
    public string? ProductName { get; set; }
    public string UomId { get; set; } = null!;
    public string? UomCode { get; set; }

    /// <summary>
    /// ✅ ชื่อหน่วย (2 ภาษา) จากตาราง uoms.name (jsonb)
    /// - ตัวอย่าง: { "en": "kg", "th": "กิโลกรัม" }
    /// </summary>
    public MultiLangString? UomName { get; set; }

    /// <summary>
    /// ✅ จำนวนแพ็คที่ต้องผลิต (ไม่มีหน่วย)
    /// - ตัวอย่าง: สั่ง 10 kg, BOM 40g/pack → PackCount = 250
    /// </summary>
    public decimal PackCount { get; set; }

    /// <summary>
    /// จำนวนวัตถุดิบที่ต้องการ = PackCount × BOM quantity
    /// - ตัวอย่าง: 250 × 40 = 10,000 gram
    /// </summary>
    public decimal RequiredQuantity { get; set; }

    /// <summary>
    /// จำนวนที่มีอยู่ใน Stock
    /// </summary>
    public decimal CurrentStock { get; set; }

    /// <summary>
    /// จำนวนที่มีอยู่ใน Reject Stock (IsReject=true)
    /// </summary>
    public decimal RejectStockQuantity { get; set; }

    /// <summary>
    /// จำนวนที่แนะนำให้สั่ง (Required - Current Stock)
    /// </summary>
    public decimal SuggestedQuantity { get; set; }

    /// <summary>
    /// จำนวนที่ user เลือก (สามารถแก้ไขได้)
    /// </summary>
    public decimal OrderedQuantity { get; set; }

    /// <summary>
    /// ✅ บอกว่าเป็นรายการที่เพิ่มมาเอง (Manual) หรือไม่
    /// - ถ้า True จะแสดงดาวสีส้มใน UI
    /// </summary>
    public bool IsManual { get; set; }

    /// <summary>
    /// ✅ บอกว่าเป็นรายการที่ความต้องการยังไม่ถูกสร้างเป็น PO (Draft)
    /// </summary>
    public bool IsMissingRequirement { get; set; }

    /// <summary>
    /// ✅ บอกว่าความต้องการนี้ถูก cover โดย PO ที่ CONFIRMED/PRINTED แล้ว
    /// - ถ้า True จะแสดงเป็น "Info" ใน UI แทนที่จะต้องสั่งซื้อ
    /// </summary>
    public bool IsCoveredByConfirmedPo { get; set; }

    public PurchaseOrderSuggestionCalcDto Calc { get; set; } = new();
}

public sealed class PurchaseOrderSuggestionSalesLineDto
{
    public string SalesOrderId { get; set; } = "";
    public string SalesOrderLineId { get; set; } = "";
    public string FinishedGoodSkuId { get; set; } = "";
    public string FinishedGoodUomId { get; set; } = "";
    public decimal OrderedQty { get; set; }
    public decimal OrderedQtyBase { get; set; }
}

public class PurchaseOrderSuggestionCalcDto
{
    // Sales orders/lines ที่ถูกใช้เป็นต้นทาง demand
    public List<string> SalesOrderIds { get; set; } = new();
    public List<PurchaseOrderSuggestionSalesLineDto> SalesLines { get; set; } = new();

    // ภาพรวม finished goods ที่ทำให้เกิดความต้องการวัตถุดิบนี้
    public List<FinishedGoodCalcDto> FinishedGoods { get; set; } = new();

    // สูตรการคำนวณ required ของ material นี้ (แตก BOM + scrap)
    public List<MaterialContributionDto> MaterialContributions { get; set; } = new();

    // สรุปสมการสุดท้าย (ใช้ได้ทั้ง Summary และ MaterialSummary)
    public MaterialCalcSummaryDto? MaterialSummary { get; set; }
    public PurchaseOrderSuggestionCalcSummaryDto Summary { get; set; } = new();
}

public sealed class PurchaseOrderSuggestionMaterialContributionDto
{
    public string FinishedGoodSkuId { get; set; } = "";

    // shortfall ของ finished good (base)
    public decimal ShortageBase { get; set; }

    // BOM line (material per 1 base finished-good)
    public decimal BomQtyPerBase { get; set; }
    public string BomUomId { get; set; } = "";

    // scrap
    public decimal? ScrapFactorPercent { get; set; }

    // ผลคำนวณ
    public decimal RequiredBeforeScrap { get; set; }   // BomQtyPerBase * ShortageBase
    public decimal RequiredAfterScrap { get; set; }    // RequiredBeforeScrap * (1 + scrap/100)
}

public sealed class PurchaseOrderSuggestionCalcSummaryDto
{
    public decimal RequiredQuantity { get; set; }      // รวมหลัง scrap
    public decimal CurrentStock { get; set; }
    public decimal SuggestedQuantity { get; set; }     // max(0, Required - Stock)
    public decimal OrderedQuantity { get; set; }       // default = Suggested
}
public sealed class PurchaseOrderSuggestionFinishedGoodCalcDto
{
    public string FinishedGoodSkuId { get; set; } = "";
    public decimal DemandBase { get; set; }            // รวม demand ของวันนั้น (base)
    public decimal StockAvailable { get; set; }        // stock (AVAILABLE) - pending deliveries
    public decimal TotalStock { get; set; }            // raw stock sum
    public decimal PendingDeliveries { get; set; }     // raw pending sum
    public decimal ShortageBase { get; set; }          // max(0, DemandBase - StockAvailable)
}

public class FinishedGoodCalcDto
{
    public string FinishedProductSkuId { get; set; } = "";
    public decimal TotalDemand { get; set; }
    public decimal TotalStock { get; set; }
    public decimal TotalPendingDeliveries { get; set; }
    public decimal AvailableForDelivery { get; set; }
    public decimal Shortage { get; set; }

    // แยกว่ามาจาก sales order line ไหนบ้าง
    public List<SalesOrderLineInputDto> SalesOrderLines { get; set; } = new();
}

public class SalesOrderLineInputDto
{
    public string SalesOrderId { get; set; } = "";
    public string SalesOrderLineId { get; set; } = "";
    public string UomId { get; set; } = "";
    public decimal Quantity { get; set; }
}

public class MaterialContributionDto
{
    public string FinishedProductSkuId { get; set; } = "";
    public string SalesOrderId { get; set; } = "";
    public string SalesOrderLineId { get; set; } = "";

    // demand ที่มาจาก line นี้ (อันที่ถูกเอาไปรวมเป็น totalDemand)
    public decimal SalesLineQty { get; set; }

    // shortage ของ finished good (หลังหัก stock+pending แล้ว)
    public decimal FinishedShortage { get; set; }

    // BOM
    public string MaterialId { get; set; } = "";
    public string UomId { get; set; } = "";
    public decimal BomQtyPer1Finished { get; set; }
    public decimal? ScrapFactor { get; set; }

    // required ที่ได้จาก line นี้ (หลัง scrap)
    public decimal RequiredFromThisLine { get; set; }
}

public class MaterialCalcSummaryDto
{
    public decimal RequiredQuantity { get; set; }
    public decimal CurrentStock { get; set; }
    public decimal SuggestedQuantity { get; set; }
    public decimal OrderedQuantity { get; set; }
}

public class PurchaseOrderSuggestionsResponseDto
{
    public DateTime Date { get; set; }
    public List<PurchaseOrderSuggestionDto> Suggestions { get; set; } = new();
    
    /// <summary>
    /// วัตถุดิบที่ต้องการแต่ยังไม่มี Supplier ผูกไว้
    /// </summary>
    public List<PCF.API.Modules.SalesOrder.Dtos.MissingSupplierMaterialDto> MissingSupplierMaterials { get; set; } = new();
    
    /// <summary>
    /// ✅ NEW: Finished Goods ที่มี Reject Stock พร้อมใช้งาน
    /// - Frontend จะแสดงเป็น Toggle ให้ user เลือกว่าจะใช้ Reject Stock หรือไม่
    /// - ถ้าเลือกใช้ จะลด Production Demand และลดวัตถุดิบที่ต้องสั่งซื้อ
    /// </summary>
    public List<FinishedGoodRejectStockDto> FinishedGoodsWithRejectStock { get; set; } = new();
}

/// <summary>
/// DTO สำหรับแสดง Finished Good ที่มี Reject Stock
/// </summary>
public class FinishedGoodRejectStockDto
{
    public string ProductSkuId { get; set; } = null!;
    public string? ProductSkuCode { get; set; }
    public string? ProductName { get; set; }
    public string? UomId { get; set; }
    public string? UomCode { get; set; }
    
    /// <summary>
    /// จำนวน Reject Stock ที่มี
    /// </summary>
    public decimal RejectStockQuantity { get; set; }
    
    /// <summary>
    /// จำนวน Demand ทั้งหมดของ Finished Good นี้ (จาก Sales Orders)
    /// </summary>
    public decimal TotalDemand { get; set; }
}

/// <summary>
/// DTO สำหรับ Confirm Purchase Order และสร้าง Goods Receipt
/// </summary>
public class ConfirmPurchaseOrdersRequestDto
{
    public string UserId { get; set; } = null!;
    public List<PurchaseOrderConfirmItemDto> PurchaseOrders { get; set; } = new();
}

public class PurchaseOrderConfirmItemDto
{
    /// <summary>
    /// อ้างอิง PO เดิม (กรณีระบบมี purchase_orders อยู่แล้ว) หรือ null สำหรับ virtual suggestions
    /// </summary>
    public string? PurchaseOrderId { get; set; }

    /// <summary>
    /// ✅ รองรับกรณี "Virtual suggestions" (ยังไม่ได้ insert purchase_orders) 
    /// Frontend ควรส่ง SupplierId มาด้วย เพื่อให้ API สร้าง PO ใหม่ได้
    /// </summary>
    public string? SupplierId { get; set; }

    /// <summary>
    /// ✅ Warehouse ปลายทาง (ถ้าไม่ส่งมา จะใช้ค่าเดิมของ PO หรือปล่อยว่าง)
    /// </summary>
    public string? WarehouseId { get; set; }

    /// <summary>
    /// ✅ วันที่ของรายการ (ใช้สำหรับหา PO/PO Lines ที่ "วันเดียวกัน" เพื่อ upsert)
    /// </summary>
    public DateTime? OrderDate { get; set; }

    /// <summary>
    /// ✅ NEW: SalesOrderIds ที่เกี่ยวข้องกับ PO นี้ (ใช้สำหรับ track ว่า SO ไหนถูก process แล้ว)
    /// </summary>
    public List<string>? SalesOrderIds { get; set; }

    /// <summary>
    /// ✅ NEW: วันที่ส่งมอบของ
    /// </summary>
    public DateTime? ExpectedDeliveryDate { get; set; }

    public List<PurchaseOrderLineConfirmDto> Lines { get; set; } = new();
}

public class PurchaseOrderLineConfirmDto
{
    public string? PurchaseOrderLineId { get; set; }
    public string ProductSkuId { get; set; } = null!;
    
    public decimal MustProduce { get; set; }
    /// <summary>
    /// ✅ UOM ที่ user เลือก (ถ้าไม่ส่งมา จะ fallback ไปใช้ product_skus.uom_id)
    /// </summary>
    public string? UomId { get; set; }

    public decimal OrderedQuantity { get; set; }
}

public class ConfirmPurchaseOrdersResponseDto
{
    public int PurchaseOrdersConfirmed { get; set; }
    public int GoodsReceiptsCreated { get; set; }
    public List<string> GoodsReceiptIds { get; set; } = new();
    public string Message { get; set; } = "";
}

/// <summary>
/// Response สำหรับ Confirm Ready to Ship
/// </summary>
public class ConfirmReadyToShipResponseDto
{
    public string Message { get; set; } = null!;
    public int SalesOrdersProcessed { get; set; }
    public int DeliveryOrdersCreated { get; set; }
    public List<string> DeliveryOrderIds { get; set; } = new();
}

/// <summary>
/// Request สำหรับ Confirm Ready to Ship
/// </summary>
public class ConfirmReadyToShipRequestDto
{
    public string UserId { get; set; } = null!;
    public List<ConfirmReadyToShipOrderDto> SalesOrders { get; set; } = new();
}

public class ConfirmReadyToShipOrderDto
{
    public string SalesOrderId { get; set; } = null!;
    public List<ConfirmReadyToShipLineDto> Lines { get; set; } = new();
}

public class ConfirmReadyToShipLineDto
{
    public string SalesOrderLineId { get; set; } = null!;
    public decimal DeliveryQuantity { get; set; }
}

/// <summary>
/// Response สำหรับ Ready to Ship
/// </summary>
public class ReadyToShipResponseDto
{
    public DateTime Date { get; set; }
    public List<ReadyToShipOrderDto> SalesOrders { get; set; } = new();
}

public class ReadyToShipOrderDto
{
    public string SalesOrderId { get; set; } = null!;
    public string CustomerId { get; set; } = null!;
    public string? CustomerName { get; set; }
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = null!;
    public List<ReadyToShipLineDto> Lines { get; set; } = new();
}

public class ReadyToShipLineDto
{
    public string SalesOrderLineId { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;
    public string? ProductSkuCode { get; set; }
    public string? ProductName { get; set; }
    public string UomId { get; set; } = null!;
    public string? UomCode { get; set; }
    public decimal OrderedQuantity { get; set; }
    public decimal AvailableStock { get; set; }
    public decimal MaxDeliverable { get; set; } // จำนวนสูงสุดที่ส่งได้
    public bool IsFullyAvailable { get; set; } // ของพอหรือไม่
    public string? ProductionBatchId { get; set; } // ถ้ามี production batch
    public bool HasPendingDelivery { get; set; } // มี delivery รอส่งหรือไม่
}