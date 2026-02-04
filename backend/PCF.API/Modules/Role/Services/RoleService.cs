using PCF.API.Data;
using PCF.API.Modules.Role.Dtos;
using Microsoft.EntityFrameworkCore;
using PCF.API.Models;
using PCF.API.Utils;
using System.ComponentModel.DataAnnotations;
using PCF.API.Exceptions;

namespace PCF.API.Modules.Role.Services;

public class RoleService(PCFDbContext context) : IRoleService
{
    public async Task<PaginatedRoleResponseDto> GetAllRolesAsync(int page, int limit, string? keyword,string lang = "th")
    {
        if (limit <= 0) limit = 10;
        if (page <= 0) page = 1;

        keyword = keyword?.ToLower();
        var query = context.Roles.AsQueryable().AsNoTracking();

        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(r => 
                (lang == "th" && r.Name.Th != null && r.Name.Th.ToLower().Contains(keyword)) ||
                (lang == "en" && r.Name.En != null && r.Name.En.ToLower().Contains(keyword)) ||
                (lang == "en" && r.DisplayName.En != null && r.DisplayName.En.ToLower().Contains(keyword)) ||
                (lang == "th" && r.DisplayName.Th != null && r.DisplayName.Th.ToLower().Contains(keyword)) ||
                (r.Description != null && r.Description.ToLower().Contains(keyword))
            );
        }

        var total = await query.CountAsync();

        var items = await query.OrderBy(v => v.Active)
            .ThenBy(r => r.Name)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(r => new RoleDto
            {
                Id = r.Id,
                Name = r.Name,
                DisplayName = r.DisplayName,
                Description = r.Description,
                SystemRole = r.SystemRole,
                Active = r.Active,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt ?? r.CreatedAt,
                Permissions = r.RolePermissions.Select(rp => new PermissionDto
                {
                    Id = rp.PermissionId,
                    Resource = rp.Permission.Resource,
                    Action = rp.Permission.Action,
                    Description = rp.Permission.Description,
                }).ToList()
            })
            .ToListAsync();

        var pagination = PaginationHelper.Paginate(total, page, limit);
        pagination.PageTotalItems = items.Count;

        return new PaginatedRoleResponseDto
        {
            Data = items,
            Pagination = pagination
        };
    }

    public async Task<RoleDto?> GetRoleByIdAsync(string id)
    {
        var role = await context.Roles
            .Where(r => r.Id == id)
            .Include(r => r.RolePermissions).ThenInclude(rolePermission => rolePermission.Permission)
            .FirstOrDefaultAsync();
        if (role == null)
        {
            throw new BadHttpRequestException("Role Not Found.", StatusCodes.Status404NotFound);
        }
        // var permission = await context.Permissions.ToListAsync();
        var res = new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
            DisplayName = role.DisplayName,
            Description = role.Description,
            SystemRole = role.SystemRole,
            Active = role.Active,
            CreatedAt = role.CreatedAt,
            UpdatedAt = role.UpdatedAt ?? role.CreatedAt,
            Permissions = role.RolePermissions.Select(v => new PermissionDto
            {
                Id = v.PermissionId
            }).ToList()
        };

        return res;
    }

    public async Task<RoleDto> CreateRoleAsync(CreateRoleDto roleDto)
    {
        if (!string.IsNullOrEmpty(roleDto.Name.En) && await context.Roles.AnyAsync(r => r.Name.En == roleDto.Name.En))
        {
            throw new AppException(roleDto.Name.En + " This Name Already Used");
        }
        if (!string.IsNullOrEmpty(roleDto.Name.Th) && await context.Roles.AnyAsync(r => r.Name.Th == roleDto.Name.Th))
        {
            throw new AppException(roleDto.Name.Th + " This Name Already Used");
        }
        var role = new Models.Role
        {
            Name = roleDto.Name,
            DisplayName = roleDto.DisplayName,
            Description = roleDto.Description,
            SystemRole = roleDto.SystemRole,
            Active = true,
            RolePermissions = roleDto.PermissionIds.Select(id => new RolePermission
            {
                PermissionId = id,
                GrantedAt = DateTime.UtcNow
            }).ToList()
        };

        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var createdRoleDto = await GetRoleByIdAsync(role.Id);
        if (createdRoleDto == null)
        {
            throw new AppException("Could not retrieve role after creation.");
        }
        return createdRoleDto;
    }

    public async Task<RoleDto?> UpdateRoleAsync(string id, UpdateRoleDto roleDto)
    {
        var role = await context.Roles.FindAsync(id);

        if (role == null)
        {
            return null;
        }

        if (roleDto.Name != null) {
            if (!string.IsNullOrEmpty(roleDto.Name.En) && await context.Roles.AnyAsync(r => r.Id != id && r.Name.En == roleDto.Name.En))
            {
                throw new AppException(roleDto.Name.En + " This Name Already Used");
            }
            if (!string.IsNullOrEmpty(roleDto.Name.Th) && await context.Roles.AnyAsync(r => r.Id != id && r.Name.Th == roleDto.Name.Th))
            {
                throw new AppException(roleDto.Name.Th + " This Name Already Used");
            }
        }

        var existingPermissions = await context.RolePermissions.Where(rp => rp.RoleId == id).ToListAsync();
        context.RolePermissions.RemoveRange(existingPermissions);
        role.RolePermissions = roleDto.PermissionIds.Select(v => new RolePermission
        {
            PermissionId = v,
            GrantedAt = DateTime.UtcNow
        }).ToList();

        if (roleDto.Name != null) role.Name = roleDto.Name;
        role.DisplayName = roleDto.DisplayName;
        if (roleDto.Description != null) role.Description = roleDto.Description;
        if (roleDto.SystemRole.HasValue) role.SystemRole = roleDto.SystemRole.Value;
        if (roleDto.Active.HasValue) role.Active = roleDto.Active.Value;
        
        role.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        return await GetRoleByIdAsync(id);
    }

    public async Task<bool> DeleteRoleAsync(string id)
    {
        var role = await context.Roles.FindAsync(id);
        if (role == null)
        {
            return false;
        }

        context.Roles.Remove(role);
        await context.SaveChangesAsync();
        return true;
    }
}
