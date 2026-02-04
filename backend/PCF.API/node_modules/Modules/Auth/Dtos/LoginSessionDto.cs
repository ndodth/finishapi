namespace PCF.API.Modules.Auth.Dtos;

public class LoginSessionDto
{
    public string Id { get; set; } = null!;
    public string SessionToken { get; set; } = null!;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceInfo { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime LastActivityAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool Active { get; set; }
}
