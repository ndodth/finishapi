using PCF.API.Modules.SalesOrder.Dtos;
using PCF.API.Models;
namespace PCF.API.Modules.SalesOrder.Services;

public interface ISalesOrderService
{
    Task<PagedResult<SalesOrderListItemDto>> GetSalesOrdersAsync(SalesOrderListQuery q);
    Task<SalesOrderDetailDto?> GetSalesOrderByIdAsync(string id, bool includeLines = true);
    Task<SalesOrderCreateResponse> CreateAsync(SalesOrderCreateRequest req, string currentUserId);
    Task<SalesOrderConfirmResponse> ConfirmAsync(string salesOrderId, string currentUserId, bool allowMissingSuppliers);
    Task<SalesOrderUpdateResponse> UpdateDraftAsync(string salesOrderId, SalesOrderUpdateRequest req, string currentUserId);
    Task DeleteAsync(string salesOrderId);
    Task<byte[]> ExportCustomerOrderXlsxAsync(DateOnly date);
    Task<SalesOrderImportPreviewResponse> ImportExcelPreviewAsync(IFormFile file, string customerId);
    Task<SalesOrderImportPreviewResponse> ImportExcelPreviewAsync(IFormFile file, string customerId, bool createOrder);
    Task<SalesOrderDetailDto?> GetLatestByCustomerAsync(string customerId);
    Task CancelAsync(string salesOrderId, string currentUserId);
}

