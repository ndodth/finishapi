using PCF.API.Modules.StockMove.Dtos;

namespace PCF.API.Modules.StockMove.Services;

public interface IStockMoveService
{
    Task<IEnumerable<StockMoveDto>> GetAllAsync();
    Task<StockMoveDto?> GetByIdAsync(string id);
    Task<IEnumerable<StockMoveDto>> GetByProductSkuIdAsync(string productSkuId);
    Task<IEnumerable<StockMoveDto>> GetByStockLotIdAsync(string stockLotId);
    Task<IEnumerable<StockMoveDto>> GetByReferenceAsync(string referenceType, string referenceId);
    Task<StockMoveDto> CreateAsync(CreateStockMoveDto dto, string? userId = null);
    
    /// <summary>
    /// สร้าง Stock Move สำหรับ Delivery (OUT) พร้อมตัด StockLot
    /// </summary>
    Task<StockMoveDto> CreateDeliveryOutMoveAsync(
        string productSkuId,
        string stockLotId,
        string? fromWarehouseId,
        decimal quantity,
        string uomId,
        string deliveryOrderId,
        string? userId = null);
}
