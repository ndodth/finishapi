using System.Collections.Generic;
using PCF.API.Models;

namespace PCF.API.Modules.SalesOrder.Dtos;

public class SalesOrderImportLinePreview
{
    public int RowNo { get; set; }
    public string ProductCode { get; set; } = "";
    public string ItemText { get; set; } = "";     // คอลัมน์ “รายการ”
    public decimal Quantity { get; set; }
    public string UomText { get; set; } = "";
    public string? NoteText { get; set; }
    public string? SourceSheetName { get; set; }
    
    // ✅ NEW: resolved master-data (optional)
    public string? ProductSkuId { get; set; }
    public string? MatchedSkuCode { get; set; }
    public MultiLangString? ProductSkuName { get; set; }

    public string? UomId { get; set; }
    public MultiLangString? UomName { get; set; }

    // ✅ NEW: reason/status (optional)
    public string? ResolveStatus { get; set; }  // e.g. OK / SKU_NOT_FOUND / UOM_NOT_FOUND / SKU_UOM_NOT_FOUND
}

public class SalesOrderImportPreviewResponse
{
    public string CustomerId { get; set; } = "";
    public string? CustomerCode { get; set; }
    public MultiLangString? CustomerName { get; set; }

    public string FileName { get; set; } = "";
    public string SheetName { get; set; } = "";

    public int LineCount { get; set; }
    public List<SalesOrderImportLinePreview> Lines { get; set; } = new();

    public List<string> Warnings { get; set; } = new();
    // ✅ NEW: optional create result
    public bool? Created { get; set; }
    public string? CreatedOrderId { get; set; }
    public int? CreatedLineCount { get; set; }
}
