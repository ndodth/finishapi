using PCF.API.Models;
using PCF.API.Modules.Auth.Dtos;

namespace PCF.API.Modules.Auth.Services;

/// <summary>
/// Interface สำหรับ Permission Service
/// </summary>
public interface IPermissionService
{
    Task<PaginatedPermissionResponseDto> GetAllPermissionsAsync(int page, int limit, string? keyword);
    Task<List<string>> GetUserPermissionsAsync(string userId);
    Task<List<string>> GetUserRolesAsync(string userId);
    Task<bool> HasPermissionAsync(string userId, string resource, string action);
    Task<bool> HasAnyPermissionAsync(string userId, params string[] permissions);
    Task<bool> HasAllPermissionsAsync(string userId, params string[] permissions);
}
