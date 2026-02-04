using System.ComponentModel.DataAnnotations;

namespace PCF.API.Modules.Auth.Dtos;

/// <summary>
/// DTO สำหรับ User Registration
/// </summary>
public class RegisterDto
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(64, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 64 characters")]
    [RegularExpression(@"^[a-zA-Z][a-zA-Z0-9_]*$", ErrorMessage = "Username must start with a letter and contain only letters, numbers, and underscores")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(256, ErrorMessage = "Email cannot exceed 256 characters")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
        ErrorMessage = "Password must contain at least one uppercase letter, one lowercase letter, one number, and one special character")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Confirm Password is required")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = null!;

    [StringLength(128, ErrorMessage = "First name cannot exceed 128 characters")]
    public string? FirstName { get; set; }

    [StringLength(128, ErrorMessage = "Last name cannot exceed 128 characters")]
    public string? LastName { get; set; }

    [Phone(ErrorMessage = "Invalid phone number")]
    [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters")]
    public string? Phone { get; set; }
    
    public string? Role { get; set; }
    public List<string> ProductionLines { get; set; } = [];
}
