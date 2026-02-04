namespace PCF.API.Modules.Auth.Dtos;

public class LogoutRequestDto
{
    public string RefreshToken { get; set; } = null!;
    public string UserId { get; set; } = null!;
}
