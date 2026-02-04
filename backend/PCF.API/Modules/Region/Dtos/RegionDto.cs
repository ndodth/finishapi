using PCF.API.Models;

namespace PCF.API.Modules.Region.Dtos;

public class RegionDto
{
    public string? Id { get; set; }

    public MultiLangString Name { get; set; } = new();
}
