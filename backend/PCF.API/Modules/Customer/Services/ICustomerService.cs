using PCF.API.Modules.Customer.Dtos;

namespace PCF.API.Modules.Customer.Services;

public interface ICustomerService
{
    Task<List<CustomerDto>> GetAllAsync();
    Task<CustomerDto?> GetByIdAsync(string id);
    Task<CustomerDto> CreateAsync(CustomerDto dto);
    Task<UpdateCustomerDto?> UpdateAsync(string id, UpdateCustomerDto dto, string? empId);
    Task<bool> DeleteAsync(string id);
   Task<CustomerDto?> ToggleActiveAsync(string id);

}
