using PCF.API.Modules.Customer.Dtos;

namespace PCF.API.Modules.Customer.Services;

public interface ICustomerBranchService
{
    Task<List<CustomerBranchDto>> GetAllAsync();
    Task<List<CustomerBranchDto>> GetByCustomerIdAsync(string customerId);
    Task<CustomerBranchDto?> GetByIdAsync(string id);
    Task<CustomerBranchDto> CreateAsync(CreateCustomerBranchRequest request);
    Task<CustomerBranchDto?> UpdateAsync(string id, UpdateCustomerBranchRequest request);
    Task<CustomerBranchDto?> ToggleActiveAsync(string id);
    Task<bool> DeleteAsync(string id);
}
