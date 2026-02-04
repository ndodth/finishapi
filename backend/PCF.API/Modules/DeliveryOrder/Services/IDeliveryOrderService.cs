using PCF.API.Modules.DeliveryOrder.Dtos;

namespace PCF.API.Modules.DeliveryOrder.Services;

public interface IDeliveryOrderService
{
    /// <summary>
    /// ดึงรายการ Delivery Order ทั้งหมด
    /// </summary>
    Task<IEnumerable<DeliveryOrderDto>> GetAllAsync();

    /// <summary>
    /// ดึง Delivery Order ตาม ID
    /// </summary>
    Task<DeliveryOrderDto?> GetByIdAsync(string id);

    /// <summary>
    /// ดึง Delivery Order ตาม Customer Branch ID
    /// </summary>
    Task<IEnumerable<DeliveryOrderDto>> GetByCustomerBranchIdAsync(string customerBranchId);

    /// <summary>
    /// ดึง Delivery Order ตาม Status
    /// </summary>
    Task<IEnumerable<DeliveryOrderDto>> GetByStatusAsync(string status);

    /// <summary>
    /// ดึง Delivery Order ตาม Production Batch ID
    /// </summary>
    Task<IEnumerable<DeliveryOrderDto>> GetByProductionBatchIdAsync(string productionBatchId);

    /// <summary>
    /// สร้าง Delivery Order ใหม่ พร้อม Lines
    /// </summary>
    Task<DeliveryOrderDto> CreateAsync(CreateDeliveryOrderDto dto, string? userId = null);

    /// <summary>
    /// อัปเดต Delivery Order
    /// </summary>
    Task<DeliveryOrderDto?> UpdateAsync(string id, UpdateDeliveryOrderDto dto, string? userId = null);

    /// <summary>
    /// อัปเดตสถานะ Delivery Order
    /// </summary>
    Task<DeliveryOrderDto?> UpdateStatusAsync(string id, string status, string? userId = null);

    /// <summary>
    /// ลบ Delivery Order
    /// </summary>
    Task<bool> DeleteAsync(string id);

    /// <summary>
    /// สร้าง Delivery Orders หลายสาขา พร้อมตัดสต็อก, สร้าง StockMove, และอัพเดท ProductionOrder/SalesOrder
    /// </summary>
    Task<MultiBranchDeliveryResultDto> CreateMultiBranchDeliveryAsync(
        CreateMultiBranchDeliveryDto dto,
        string? userId = null);
}
