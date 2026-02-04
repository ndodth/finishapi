using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PCF.API.Extensions;
using PCF.API.Modules.Auth.Dtos;
using PCF.API.Modules.Auth.Services;

namespace PCF.API.Modules.Auth.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService,IPermissionService permissionService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        try
        {
            var (ipAddress, userAgent, deviceInfo) = HttpContext.GetClientInfo();
            if (ipAddress == null || userAgent == null)
                return BadRequest(new { message = "Invalid client information" });
            var result = await authService.LoginAsync(loginDto, ipAddress, userAgent, deviceInfo);
            return Ok(result);

        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var (ipAddress, userAgent, deviceInfo) = HttpContext.GetClientInfo();
            if (ipAddress != null && userAgent != null)
            {
                var result = await authService.RegisterAsync(registerDto, ipAddress, userAgent, deviceInfo,userId);
                return Ok(result);
            }
            return BadRequest(new { message = "Invalid client information" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequestDto request)
    {
        try
        {
            var (ipAddress, _, _) = HttpContext.GetClientInfo();
            // Assuming UserId is passed in body for stateless logout, or retrieved from claims
            if (ipAddress != null)
            {
                await authService.LogoutAsync(request.RefreshToken, request.UserId, ipAddress);
                return Ok(new { message = "Logout successful" });
            }
            return BadRequest(new { message = "Invalid client information" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        try
        {
            var (ipAddress, _, deviceInfo) = HttpContext.GetClientInfo();
            if (ipAddress != null)
            {
                var result = await authService.RefreshTokenAsync(request.RefreshToken, ipAddress, deviceInfo);
                return Ok(result);
            }
            return BadRequest(new { message = "Invalid client information" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        try
        {
            // Assuming UserId is retrieved from JWT claims in a real scenario
            // For now, using dto.UserId as it was in the original command
            await authService.ChangePasswordAsync(dto.UserId, dto.CurrentPassword, dto.NewPassword, dto.ConfirmNewPassword);
            return Ok(new { message = "Password changed successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
    
    [HttpPatch("admin/change-password")]
    public async Task<IActionResult> AdminChangePassword([FromBody] AdminChangePasswordDto dto)
    {
        try
        {
            await authService.AdminChangePasswordAsync(dto.UserId, dto.NewPassword, dto.ConfirmNewPassword);
            return Ok(new { message = "Password changed successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("users/{userId}/profile")]
    public async Task<IActionResult> UpdateUserProfile(string userId, [FromBody] UpdateProfileDto dto)
    {
        try
        {
            var user = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var (ipAddress, _, _) = HttpContext.GetClientInfo();
            var result = await authService.UpdateUserProfileAsync(userId, dto.Email, dto.FirstName, dto.LastName, dto.Phone, ipAddress,dto.Role,dto.Username,dto.ProductionLines,user);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("users/{userId}/theme")]
    public async Task<IActionResult> UpdateUserTheme(string userId, [FromBody] UpdateThemeDto dto)
    {
        try
        {
            var (ipAddress, _, _) = HttpContext.GetClientInfo();
            var result = await authService.UpdateUserThemeAsync(userId, dto.ThemePreference, ipAddress);
            return Ok(new { themePreference = result });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        // This endpoint intentionally does not throw errors to prevent email enumeration
        await authService.ForgotPasswordAsync(dto.Email);
        return Ok(new { message = "If the email exists, a password reset link has been sent." });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        try
        {
            await authService.ResetPasswordAsync(dto.Token, dto.NewPassword, dto.ConfirmPassword);
            return Ok(new { message = "Password has been reset successfully. Please login with your new password." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("users/{userId}")]
    public async Task<IActionResult> GetUserById(string userId)
    {
        var user = await authService.GetUserByIdAsync(userId);
        return user == null ? NotFound() : Ok(user);
    }

    [HttpGet("users/{userId}/permissions")]
    public async Task<IActionResult> GetUserPermissions(string userId)
    {
        var permissions = await authService.GetUserPermissionsAsync(userId);
        return Ok(permissions);
    }

    [HttpGet("users/{userId}/roles")]
    public async Task<IActionResult> GetUserRoles(string userId)
    {
        var roles = await authService.GetUserRolesAsync(userId);
        return Ok(roles);
    }

    [HttpPost("check-permission")]
    public async Task<IActionResult> CheckPermission([FromBody] CheckPermissionDto dto)
    {
        var hasPermission = await authService.CheckPermissionAsync(dto.UserId, dto.Resource, dto.Action);
        return Ok(new { hasPermission });
    }

    [HttpGet("users/{userId}/sessions")]
    public async Task<IActionResult> GetLoginSessions(string userId)
    {
        var sessions = await authService.GetLoginSessionsAsync(userId);
        return Ok(sessions);
    }
    
    [HttpGet("permissions")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1, 
        [FromQuery] int limit = 0, 
        [FromQuery] string? keyword = null
    )
    {
        var result = await permissionService.GetAllPermissionsAsync(page, limit, keyword);
        return Ok(result);
    }
}
