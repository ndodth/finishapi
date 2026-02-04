using Microsoft.EntityFrameworkCore;
using PCF.API.Models;

namespace PCF.API.Modules.Auth;

/// <summary>
/// Interface สำหรับ Auth Database Context
/// </summary>
public interface IAuthDbContext
{
    DbSet<UserProductionLine> UserProductionLines { get; }
    DbSet<Models.User> Users { get; }
    DbSet<Models.Role> Roles { get; }
    DbSet<Models.Permission> Permissions { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserPermission> UserPermissions { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<LoginSession> LoginSessions { get; }
    DbSet<LoginHistory> LoginHistories { get; }
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
