using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Auth.Dtos;
using PCF.API.Utils;

namespace PCF.API.Modules.Auth.Services;

/// <summary>
/// Permission Service สำหรับตรวจสอบสิทธิ์
/// </summary>
public class PermissionService(PCFDbContext context) : IPermissionService
{
    public async Task<PaginatedPermissionResponseDto> GetAllPermissionsAsync(int page, int limit, string? keyword)
    {

        keyword = keyword?.ToLower();
        var query = context.Permissions.Where(v => v.Active).AsQueryable();

        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(p => 
                p.Resource.ToLower().Contains(keyword) ||
                p.Action.ToLower().Contains(keyword)
            );
        }

        var total = await query.CountAsync();

        IQueryable<Permission> queryResult = query
            .OrderBy(p => p.Resource)
            .ThenBy(p => p.Action);

        if (limit > 0)
        {
            queryResult = queryResult
                .Skip((page - 1) * limit)
                .Take(limit);
        }

        var items = await queryResult
            .Select(p => new PermissionDto
            {
                Id = p.Id,
                Resource = p.Resource,
                Action = p.Action,
                Name = p.Name,
                Description = p.Description,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        var pagination = PaginationHelper.Paginate(total, page, limit);
        pagination.PageTotalItems = items.Count;

        return new PaginatedPermissionResponseDto
        {
            Data = items,
            Pagination = pagination
        };
    }

    public async Task<List<string>> GetUserPermissionsAsync(string userId)
    {
        // Get permissions from roles
        var rolePermissions = await context.UserRoles
            .Where(ur => ur.UserId == userId && ur.Role.Active)
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Resource)
            .Distinct()
            .ToListAsync();

        // Get user-specific permissions (overrides)
        var userPermissions = await context.UserPermissions
            .Where(up => up.UserId == userId &&
                        (up.ExpiresAt == null || up.ExpiresAt > DateTime.UtcNow))
            .Include(up => up.Permission)
            .ToListAsync();

        var permissions = rolePermissions.ToHashSet();

        // Apply user permission overrides
        foreach (var userPerm in userPermissions)
        {
            // var permissionName = $"{userPerm.Permission.Resource}.{userPerm.Permission.Action}";
            var permissionName = userPerm.Permission.Resource;

            if (userPerm.Granted)
            {
                permissions.Add(permissionName);
            }
            else
            {
                permissions.Remove(permissionName);
            }
        }

        return permissions.ToList();
    }

    public async Task<List<string>> GetUserRolesAsync(string userId)
    {
        return await context.UserRoles
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role.Name.En)
            .ToListAsync();
    }

    public async Task<bool> HasPermissionAsync(string userId, string resource, string action)
    {
        // Check user-specific permission first (override)
        var userPermission = await context.UserPermissions
            .Include(up => up.Permission)
            .FirstOrDefaultAsync(up =>
                up.UserId == userId &&
                up.Permission.Resource == resource &&
                up.Permission.Action == action &&
                (up.ExpiresAt == null || up.ExpiresAt > DateTime.UtcNow));

        if (userPermission != null)
        {
            return userPermission.Granted;
        }

        // Check role permissions
        var hasRolePermission = await context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions)
            .AnyAsync(rp =>
                rp.Permission.Resource == resource &&
                rp.Permission.Action == action);

        return hasRolePermission;
    }

    public async Task<bool> HasAnyPermissionAsync(string userId, params string[] permissions)
    {
        foreach (var permission in permissions)
        {
            var parts = permission.Split('.');
            if (parts.Length == 2 && await HasPermissionAsync(userId, parts[0], parts[1]))
            {
                return true;
            }
        }

        return false;
    }

    public async Task<bool> HasAllPermissionsAsync(string userId, params string[] permissions)
    {
        foreach (var permission in permissions)
        {
            var parts = permission.Split('.');
            if (parts.Length != 2 || !await HasPermissionAsync(userId, parts[0], parts[1]))
            {
                return false;
            }
        }

        return true;
    }
}
