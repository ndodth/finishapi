namespace PCF.API.Modules.Auth.Dtos;

public class CheckPermissionDto
{
    public string UserId { get; set; } = null!;
    public string Resource { get; set; } = null!;
    public string Action { get; set; } = null!;
}
