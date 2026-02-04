using PCF.API.Modules.Allocation.Dtos;

namespace PCF.API.Modules.Allocation.Services;

public interface IAllocationService
{
    Task<List<AllocationDto>> GetAllAsync();
    Task<List<AllocationDto>> GetByRoundAsync(string roundId);
    Task<AllocationDto?> GetByIdAsync(string id);
    Task<AllocationDto> CreateAsync(AllocationDto dto);
    Task<AllocationDto?> UpdateAsync(string id, AllocationDto dto);
    Task<bool> DeleteAsync(string id);
}
