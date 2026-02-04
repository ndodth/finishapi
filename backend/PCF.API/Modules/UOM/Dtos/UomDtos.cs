
using PCF.API.Models;

namespace PCF.API.Modules.UOM.Dtos;

public class UomDto
{
    public string Id { get; set; } = null!;
    public string Code { get; set; } = null!;
    public MultiLangString Name { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public record CreateUomDto(
    string Code,
    MultiLangString Name
);

public record UpdateUomDto(
    string Code,
    MultiLangString Name
);
