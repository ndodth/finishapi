namespace PCF.API.Modules.Auth;

/// <summary>
/// Interface สำหรับ JWT Service
/// </summary>
public interface IJwtService
{
    /// <summary>
    /// สร้าง Access Token (JWT)
    /// </summary>
    string GenerateAccessToken(string userId, string username, List<string> roles, List<string> permissions);

    /// <summary>
    /// สร้าง Refresh Token (Random string)
    /// </summary>
    string GenerateRefreshToken();

    /// <summary>
    /// Validate และ decode JWT token
    /// </summary>
    bool ValidateToken(string token, out string userId);
}
