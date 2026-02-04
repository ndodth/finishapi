using PCF.API.Models;

namespace PCF.API.Modules.Receiving.Dtos;

public class DailyReceivingFilterDto
{
    /// <summary>
    /// ถ้าส่ง FromDate / ToDate จะใช้ช่วงวันที่
    /// ถ้าไม่ส่งอะไรเลย จะ default เป็นวันนี้
    /// </summary>
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public string? SupplierId { get; set; }
    public string? WarehouseId { get; set; }

    /// <summary>
    /// ถ้าอยาก filter ตามสถานะ PO เช่น CONFIRMED, APPROVED
    /// ถ้าไม่ส่ง จะไม่ filter ที่ status
    /// </summary>
    public string? Status { get; set; }
}

/// <summary>
/// 1 แถว = 1 วัน + 1 SKU + 1 หน่วยนับ รวมจำนวนทั้งหมดของวันนั้น
/// </summary>
public class DailyReceivingRowDto
{
    public DateTime OrderDate { get; set; }

    public string ProductSkuId { get; set; } = default!;
    public string SkuCode { get; set; } = default!;
    public string ProductNameTh { get; set; } = string.Empty;
    public string ProductNameEn { get; set; } = string.Empty;

    public string UomId { get; set; } = default!;
    public string UomCode { get; set; } = default!;
    public string UomName { get; set; } = default!;

    public decimal TotalQuantity { get; set; }
}
