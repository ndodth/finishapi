
using System.ComponentModel.DataAnnotations;

namespace PCF.API.Modules.User.Dto;

public class CreateUserDto
{
    [Required]
    [StringLength(64)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [StringLength(128)]
    public string? FirstName { get; set; }

    [StringLength(128)]
    public string? LastName { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }
    
    public bool Active { get; set; } = true;

    public ICollection<string> RoleIds { get; set; } = new List<string>();
}
