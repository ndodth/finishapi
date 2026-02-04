using System;
using System.Collections.Generic;

namespace PCF.API.Modules.GoodsReceipts.Dtos;

public class GoodsReceiptUpsertReceiveRequest
{
    // filter หา GR ได้ 3 แบบ: ส่ง PO, ส่ง receiptDate, หรือส่งทั้งสอง
    public string? PurchaseOrderId { get; set; }
    public DateTime? ReceiptDate { get; set; }  // ใช้เป็น “วัน” เพื่อหา GR (Bangkok day range)

    /// <summary>
    /// โหมดการอัปเดต receivedQuantity (NEW)
    /// - ADD    : รับเพิ่ม (delta) และ “รับเกิน ordered ได้”
    /// - RETURN : คืนสินค้า “บางส่วน” (delta) คืนได้ไม่เกินยอดที่เคยรับ
    /// - RESET  : คืนสินค้าทั้งหมดของรายการนั้น (ตั้งเป็น 0)
    ///
    /// Backward compatible:
    /// - SET จะถูก map เป็น RETURN (เพื่อให้ FE เก่ายังเรียกได้)
    /// </summary>
    public string Mode { get; set; } = "ADD";

    /// <summary>
    /// [Deprecated] คงไว้เพื่อ compatibility กับ FE/Client เดิม
    /// โค้ดใหม่จะไม่ใช้ AllowDecrease แล้ว (เพราะ RETURN/RESET คุมการลดแทน)
    /// </summary>
    public bool AllowDecrease { get; set; } = false;

    // รายการที่จะอัปเดต received_quantity
    public List<GoodsReceiptReceiveLineInput> Lines { get; set; } = new();
}

public class GoodsReceiptReceiveLineInput
{
    public string? PoLineId { get; set; }       // แนะนำให้ส่งเสมอ
    public string ProductSkuId { get; set; } = null!;

    /// <summary>
    /// ปริมาณที่ส่งมา:
    /// - mode=ADD    : จำนวน “รับเพิ่ม” (delta)
    /// - mode=RETURN : จำนวน “คืนสินค้า” (delta)
    /// - mode=RESET  : ถูก ignore (หรือส่ง 0 ก็ได้)
    ///
    /// Backward compatible:
    /// - mode=SET จะถูก map เป็น RETURN
    /// </summary>
    public decimal ReceivedQuantity { get; set; }

    // ถ้าไม่ส่ง uomId มา ระบบจะพยายามอ่านจาก PO line หรือจาก GR line เดิม
    public string? UomId { get; set; }

    /// <summary>
    /// Override mode ต่อบรรทัด (optional)
    /// ถ้าไม่ส่ง จะใช้ req.Mode
    /// </summary>
    public string? LineMode { get; set; }
}
