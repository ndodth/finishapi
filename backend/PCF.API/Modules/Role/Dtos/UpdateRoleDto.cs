using System.ComponentModel.DataAnnotations;
using PCF.API.Models;

namespace PCF.API.Modules.Role.Dtos;

public class UpdateRoleDto
{
    public MultiLangString? Name { get; set; }

    public MultiLangString DisplayName { get; set; } = new();

    [StringLength(256)]
    public string? Description { get; set; }

    public bool? SystemRole { get; set; }
    public bool? Active { get; set; }
    public List<string> PermissionIds { get; set; } = [];
}