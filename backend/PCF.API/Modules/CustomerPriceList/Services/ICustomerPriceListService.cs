using PCF.API.Modules.CustomerPriceList.Dtos;

namespace PCF.API.Modules.CustomerPriceList.Services;

public interface ICustomerPriceListService
{
    Task<List<CustomerPriceListDto>> GetAllAsync();
    Task<CustomerPriceListDto?> GetByIdAsync(string id);
    Task<CustomerPriceListDto> CreateAsync(CustomerPriceListDto dto);
    Task<CustomerPriceListDto?> UpdateAsync(string id, CustomerPriceListDto dto);
    Task<bool> DeleteAsync(string id);
}
