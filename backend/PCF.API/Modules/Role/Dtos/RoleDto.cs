using PCF.API.Models;

namespace PCF.API.Modules.Role.Dtos;

public class RoleDto
{
    public string Id { get; set; } = string.Empty;
    public MultiLangString Name { get; set; } = new();
    public MultiLangString DisplayName { get; set; } = new();
    public string? Description { get; set; }
    public bool SystemRole { get; set; }
    public bool Active { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<PermissionDto> Permissions { get; set; } = [];
}

public class PermissionDto
{
    public string Id { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public MultiLangString? Description { get; set; } = new();
    // public bool Active { get; set; } = false;
}