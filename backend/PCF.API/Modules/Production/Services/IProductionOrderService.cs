using PCF.API.Modules.Production.Dtos;

namespace PCF.API.Modules.Production.Services;

public interface IProductionOrderService
{
    /// <summary>
    /// ดึงรายการ Production Order ทั้งหมด
    /// </summary>
    Task<IEnumerable<ProductionOrderDto>> GetAllAsync();
    
    /// <summary>
    /// ดึง Production Order ตาม ID
    /// </summary>
    Task<ProductionOrderDto?> GetByIdAsync(string id);
    
    /// <summary>
    /// ดึง Production Order ตาม Sales Order ID
    /// </summary>
    Task<IEnumerable<ProductionOrderDto>> GetByOrderIdAsync(string orderId);
    
    /// <summary>
    /// ดึง Production Order ตาม Status
    /// </summary>
    Task<IEnumerable<ProductionOrderDto>> GetByStatusAsync(string status);
    
    /// <summary>
    /// ดึง Production Order ตาม Production Line ID
    /// </summary>
    Task<IEnumerable<ProductionOrderDto>> GetByProductionLineIdAsync(string productionLineId);
    
    /// <summary>
    /// สร้าง Production Order ใหม่
    /// </summary>
    Task<ProductionOrderDto> CreateAsync(CreateProductionOrderDto dto, string? userId = null);
    
    /// <summary>
    /// อัปเดต Production Order
    /// </summary>
    Task<ProductionOrderDto?> UpdateAsync(string id, UpdateProductionOrderDto dto, string? userId = null);
    
    /// <summary>
    /// อัปเดตสถานะ Production Order
    /// </summary>
    Task<ProductionOrderDto?> UpdateStatusAsync(string id, string status, string? userId = null);
    
    /// <summary>
    /// ลบ Production Order
    /// </summary>
    Task<bool> DeleteAsync(string id);
    
    /// <summary>
    /// ตรวจสอบว่ามี Production Order สำหรับ Order และ ProductSku นี้แล้วหรือยัง
    /// </summary>
    Task<ProductionOrderDto?> GetExistingOrderAsync(string orderId, string productSkuId);
}
