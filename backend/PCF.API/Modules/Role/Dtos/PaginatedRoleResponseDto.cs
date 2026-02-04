using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Modules.Role.Dtos;

public class PaginatedRoleResponseDto
{
    public IEnumerable<RoleDto> Data { get; set; } = new List<RoleDto>();
    public Pagination Pagination { get; set; } = null!;
    public bool Success { get; set; } = true;
}
