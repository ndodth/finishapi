using PCF.API.Modules.PurchaseOrders.Dtos;
using PCF.API.Modules.SalesOrder.Dtos;

namespace PCF.API.Modules.PurchaseOrders.Services;

public interface IPurchaseOrdersService
{
    Task<PurchaseOrderByDateResponseDto> GetByDateAsync(DateOnly date);
    Task<ConfirmSalesToPurchaseResponseDto> ConfirmSalesToPurchaseAsync(ConfirmSalesToPurchaseRequestDto request, string? currentUserId);
    
    /// <summary>
    /// ดึงข้อมูลแนะนำการสั่งซื้อ (ของที่ stock ไม่พอ)
    /// </summary>
    Task<PurchaseOrderSuggestionsResponseDto> GetPurchaseOrderSuggestionsAsync(DateOnly date, string[]? includeRejectForSkus = null);
    
    /// <summary>
    /// ดึงข้อมูลของพร้อมส่ง (ของที่ stock เพียงพอ)
    /// </summary>
    Task<ReadyToShipResponseDto> GetReadyToShipAsync(DateOnly date);
    
    /// <summary>
    /// Confirm Purchase Orders และสร้าง Goods Receipts (สำหรับของที่ต้องสั่งซื้อ)
    /// </summary>
    Task<ConfirmPurchaseOrdersResponseDto> ConfirmPurchaseOrdersAsync(ConfirmPurchaseOrdersRequestDto request, string? currentUserId);
    
    /// <summary>
    /// Confirm Ready to Ship และสร้าง Delivery Orders (สำหรับของพร้อมส่ง)
    /// </summary>
    Task<ConfirmReadyToShipResponseDto> ConfirmReadyToShipAsync(ConfirmReadyToShipRequestDto request, string currentUserId);
    Task<byte[]> ExportSupplierPurchaseOrdersZipByDateAsync(DateOnly date);
    
    // CRUD Operations
    Task<PurchaseOrderListResponseDto> GetListAsync(int page, int limit, string? keyword, string? status, DateOnly? fromDate, DateOnly? toDate, string? supplierId, string? warehouseId);
    Task<PurchaseOrderDetailDto?> GetByIdAsync(string id);
    Task<PurchaseOrderDetailDto> CreateAsync(CreatePurchaseOrderDto dto, string? currentUserId);
    Task<PurchaseOrderDetailDto> UpdateAsync(string id, UpdatePurchaseOrderDto dto, string? currentUserId);
    Task DeleteAsync(string id);
    Task CancelAsync(string id, string? currentUserId);
    Task<PurchaseOrderSuggestionsResponseDto> GetPurchaseOrderByDateAsync(DateOnly date, string status = "CONFIRMED");
    Task<List<ExportSupplierPdfInfoDto>> GetSupplierPurchaseOrderPdfListByDateAsync(DateOnly date);
    Task<(byte[] Bytes, string FileName)> ExportSupplierPurchaseOrderPdfByDateAsync(DateOnly date, string supplierId);
    // ✅ NEW: Export CONFIRMED POs PDF
    Task<(byte[] Bytes, string FileName)> ExportConfirmedSupplierPurchaseOrderPdfByDateAsync(DateOnly date, string supplierId, string? currentUserId);

    /// <summary>
    /// ดึงข้อมูล PO สำหรับหน้ารับสินค้า (query จาก purchase_orders + received qty จาก goods_receipt_lines)
    /// </summary>
    Task<ReceiveViewResponseDto> GetReceiveViewByDateAsync(DateOnly date, string? status = null);

    /// <summary>
    /// ✅ NEW: Export PDF for a SINGLE Purchase Order by ID (not combined by supplier)
    /// </summary>
    Task<(byte[] Bytes, string FileName)> ExportPurchaseOrderPdfByIdAsync(string purchaseOrderId, string? currentUserId);

    /// <summary>
    /// ✅ NEW: Close PO (ปิด PO เมื่อ Supplier ส่งของไม่ครบ และไม่ส่งอีกแล้ว)
    /// </summary>
    Task ClosePurchaseOrderAsync(string id, string? currentUserId);
}
