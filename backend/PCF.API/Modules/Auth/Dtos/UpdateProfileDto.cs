namespace PCF.API.Modules.Auth.Dtos;

public class UpdateProfileDto
{
    public string Email { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
    public string? Role { get; set; }
    public string? Username { get; set; }
    public List<string> ProductionLines { get; set; } = [];
}
