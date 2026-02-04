
using PCF.API.Modules.Auth.Dtos;

namespace PCF.API.Modules.Auth.Services;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginDto loginDto, string ipAddress, string userAgent, string? deviceInfo);
    Task<AuthResponseDto> RegisterAsync(RegisterDto registerDto, string ipAddress, string userAgent, string? deviceInfo,string? userId);
    Task LogoutAsync(string refreshToken, string userId, string ipAddress);
    Task<AuthResponseDto> RefreshTokenAsync(string refreshToken, string ipAddress, string? deviceInfo);
    Task<UserDto?> GetUserByIdAsync(string userId);
    Task<List<string>> GetUserPermissionsAsync(string userId);
    Task<List<string>> GetUserRolesAsync(string userId);
    Task<bool> CheckPermissionAsync(string userId, string resource, string action);
    Task ChangePasswordAsync(string userId, string currentPassword, string newPassword, string confirmNewPassword);
    Task AdminChangePasswordAsync(string userId, string newPassword, string confirmNewPassword);
    Task<UserDto> UpdateUserProfileAsync(string userId, string email, string? firstName, string? lastName, string? phone, string? ipAddress,string? role,string? username,List<string> productionLines,string? userAgent);
    Task<string> UpdateUserThemeAsync(string userId, string themePreference, string? ipAddress);
    Task ForgotPasswordAsync(string email);
    Task ResetPasswordAsync(string token, string newPassword, string confirmPassword);
    Task<List<LoginSessionDto>> GetLoginSessionsAsync(string userId);
}
