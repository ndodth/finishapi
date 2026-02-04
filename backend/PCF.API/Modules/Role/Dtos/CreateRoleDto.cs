using System.ComponentModel.DataAnnotations;
using PCF.API.Models;

namespace PCF.API.Modules.Role.Dtos;

public class CreateRoleDto
{
    [Required]
    public MultiLangString Name { get; set; } = new();

    [Required]
    public MultiLangString DisplayName { get; set; } = new();

    [StringLength(256)]
    public string? Description { get; set; }

    public bool SystemRole { get; set; } = false;

    public List<string> PermissionIds { get; set; } = [];
}