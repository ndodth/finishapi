
using System.ComponentModel.DataAnnotations;

namespace PCF.API.Modules.User.Dto;

public class UpdateUserDto
{
    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(128)]
    public string? FirstName { get; set; }

    [StringLength(128)]
    public string? LastName { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }
    
    public bool? Active { get; set; }

    public ICollection<string>? RoleIds { get; set; }
}
