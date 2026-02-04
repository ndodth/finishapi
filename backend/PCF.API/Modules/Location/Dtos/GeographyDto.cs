namespace PCF.API.Modules.Location.Dtos;
using PCF.API.Models;
public class GeographyDto
{
    public int Id { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
}

public class CreateGeographyDto
{
    public MultiLangString Name { get; set; } = new MultiLangString();
}

public class UpdateGeographyDto
{
    public MultiLangString Name { get; set; } = new MultiLangString();
}
