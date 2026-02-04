namespace PCF.API.Modules.Auth.Dtos;

/// <summary>
/// DTO สำหรับ Authentication Response
/// </summary>
public class AuthResponseDto
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public int ExpiresIn { get; set; }
    public UserDto? User { get; set; }
}

/// <summary>
/// DTO สำหรับข้อมูล User
/// </summary>
public class UserDto
{
    public string Id { get; set; } = null!;
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
    public bool Active { get; set; }
    public bool EmailVerified { get; set; }
    public string ThemePreference { get; set; } = "gojo";
    public List<string> Roles { get; set; } = new();
    public List<string> Permissions { get; set; } = new();
}

/// <summary>
/// DTO สำหรับ Refresh Token Request
/// </summary>
public class RefreshTokenDto
{
    public string RefreshToken { get; set; } = null!;
}


