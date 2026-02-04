using PCF.API.Models;
using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Modules.Auth.Dtos;

public class PermissionDto
{
    public string Id { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty; // Computed property
    public MultiLangString? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}
public class PaginatedPermissionResponseDto
{
    public IEnumerable<PermissionDto> Data { get; set; } = new List<PermissionDto>();
    public Pagination Pagination { get; set; } = null!;
}