namespace PCF.API.Modules.Location.Dtos;
using PCF.API.Models;
public class ProvinceDto
{
    public int Id { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
    public int? GeographyId { get; set; }
}

public class CreateProvinceDto
{
    public MultiLangString Name { get; set; } = new MultiLangString();
    public int? GeographyId { get; set; }
}

public class UpdateProvinceDto
{
    public MultiLangString Name { get; set; } = new MultiLangString();
    public int? GeographyId { get; set; }
}
