using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;

namespace PCF.API.Modules.Auth.Services;

/// <summary>
/// Audit Service สำหรับบันทึก audit logs
/// </summary>
public class AuditService(PCFDbContext context) : IAuditService
{
    public async Task LogActivityAsync(
        string? userId,
        string? username,
        string action,
        string resource,
        string? resourceId,
        string operation,
        object? oldValues = null,
        object? newValues = null,
        string? ipAddress = null,
        string? userAgent = null)
    {
        var auditLog = new AuditLog
        {
            UserId = userId,
            Username = username,
            Action = action,
            Resource = resource,
            ResourceId = resourceId,
            Operation = operation,
            OldValuesJson = oldValues != null ? JsonSerializer.Serialize(oldValues) : null,
            NewValuesJson = newValues != null ? JsonSerializer.Serialize(newValues) : null,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = DateTime.UtcNow
        };

        context.AuditLogs.Add(auditLog);
        await context.SaveChangesAsync();
    }

    public async Task LogLoginAsync(
        string? userId,
        string username,
        bool isSuccessful,
        string? ipAddress,
        string? deviceInfo,
        string? sessionToken = null,
        string? userAgent = null,
        string? failureReason = null)
    {
        var loginHistory = new LoginHistory
        {
            UserId = userId,
            Username = username,
            Successful = isSuccessful,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            DeviceInfo = deviceInfo,
            SessionToken = sessionToken,
            FailureReason = failureReason,
            LoginAt = DateTime.UtcNow
        };

        context.LoginHistories.Add(loginHistory);

        // Also log to audit logs
        await LogActivityAsync(
            userId,
            username,
            "User.Login",
            "User",
            userId,
            AuditOperation.Login,
            null,
            new { isSuccessful, deviceInfo, failureReason },
            ipAddress,
            userAgent
        );
    }

    public async Task LogLogoutAsync(string? userId, string sessionToken, string? ipAddress)
    {
        // Update login history
        var loginHistory = await context.LoginHistories
            .Where(lh => lh.UserId == userId && lh.SessionToken == sessionToken && lh.LogoutAt == null)
            .OrderByDescending(lh => lh.LoginAt)
            .FirstOrDefaultAsync();

        if (loginHistory != null)
        {
            loginHistory.LogoutAt = DateTime.UtcNow;
        }

        // Log to audit logs
        var user = await context.Users.FindAsync(userId);
        await LogActivityAsync(
            userId,
            user?.Username,
            "User.Logout",
            "User",
            userId,
            AuditOperation.Logout,
            null,
            new { sessionToken },
            ipAddress
        );

        await context.SaveChangesAsync();
    }

    public async Task LogPermissionDeniedAsync(
        string? userId,
        string username,
        string action,
        string resource,
        string? ipAddress)
    {
        await LogActivityAsync(
            userId,
            username,
            action,
            resource,
            null,
            AuditOperation.PermissionDenied,
            null,
            new { attemptedAction = action, attemptedResource = resource },
            ipAddress
        );
    }
}
