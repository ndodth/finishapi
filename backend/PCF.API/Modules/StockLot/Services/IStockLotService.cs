using PCF.API.Modules.StockLot.Dtos;
using static PCF.API.Modules.StockLot.Dtos.PoReceivedSummaryRowDto;

namespace PCF.API.Modules.StockLot.Services;

public interface IStockLotService
{
    Task<List<StockLotDto>> GetAllAsync();
    Task<StockLotDto?> GetByIdAsync(string id);
    Task<List<StockLotDto>> GetByProductSkuAsync(string productSkuId);
    Task<List<StockLotDto>> GetByWarehouseAsync(string warehouseId);
    Task<StockLotDto> CreateAsync(CreateStockLotRequest request);
    Task<StockLotDto?> UpdateAsync(string id, UpdateStockLotRequest request);
    Task<bool> DeleteAsync(string id);
    Task<AvailableStockDto> GetAvailableStockAsync(string productSkuId, string? warehouseId = null);
    Task<decimal> GetRejectStockAsync(string productSkuId, string? warehouseId = null);
    Task<List<StockLotDto>> GetExpiringStockAsync(int days = 30);
    Task<List<StockLotDto>> GetByStatusAsync(string status);
    Task<StockLotUpsertResponse> UpsertAsync(StockLotUpsertRequest request);
    Task<List<PoReceivedSummaryRowDto>> GetPoReceivedSummaryByReceivedDateAsync(DateTime receivedDate, string? warehouseId = null);
    Task<List<PoReceiptProductSummaryDto>> GetPoReceiptSummaryAsync(
    DateTime? fromDate,
    DateTime? toDate,
    string? productSkuId = null,
    string? warehouseId = null);
    Task<decimal> GetStockBySalesOrderAsync(string salesOrderId, string productSkuId);
    Task<decimal> GetDeliveredBySalesOrderAsync(string salesOrderId, string productSkuId);
}