using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Modules.User.Dto;

public class PaginatedUserResponseDto
{
    public IEnumerable<UserDto> Data { get; set; } = new List<UserDto>();
    public Pagination Pagination { get; set; } = null!;
}
