using System.ComponentModel.DataAnnotations;

namespace PCF.API.Modules.Auth.Dtos;

/// <summary>
/// DTO สำหรับ User Login
/// </summary>
public class LoginDto
{
    [Required(ErrorMessage = "Username or email is required")]
    public string LoginKey { get; set; } = null!;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = null!;

    public string? DeviceInfo { get; set; }
}
