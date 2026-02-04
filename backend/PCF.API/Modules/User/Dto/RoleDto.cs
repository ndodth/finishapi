
using PCF.API.Models;

namespace PCF.API.Modules.User.Dto;

public class RoleDto
{
    public string Id { get; set; } = string.Empty;
    public MultiLangString Name { get; set; } = new();
    public MultiLangString DisplayName { get; set; } = new();
}
