namespace PCF.API.Modules.Auth;

/// <summary>
/// Interface สำหรับ Audit Service
/// </summary>
public interface IAuditService
{
    Task LogActivityAsync(
        string? userId,
        string? username,
        string action,
        string resource,
        string? resourceId,
        string operation,
        object? oldValues = null,
        object? newValues = null,
        string? ipAddress = null,
        string? userAgent = null);

    Task LogLoginAsync(string? userId, string username, bool successful, string? ipAddress, string? deviceInfo, string? sessionToken = null, string? userAgent = null, string? failureReason = null);
    Task LogLogoutAsync(string? userId, string sessionToken, string? ipAddress);
    Task LogPermissionDeniedAsync(string? userId, string username, string action, string resource, string? ipAddress);
}
