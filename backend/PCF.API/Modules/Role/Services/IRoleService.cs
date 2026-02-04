#nullable enable
using PCF.API.Modules.Role.Dtos;

namespace PCF.API.Modules.Role.Services;

public interface IRoleService
{
    Task<PaginatedRoleResponseDto> GetAllRolesAsync(int page, int limit, string? keyword,string lang = "th");
    Task<RoleDto?> GetRoleByIdAsync(string id);
    Task<RoleDto> CreateRoleAsync(CreateRoleDto roleDto);
    Task<RoleDto?> UpdateRoleAsync(string id, UpdateRoleDto roleDto);
    Task<bool> DeleteRoleAsync(string id);
}