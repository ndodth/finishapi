namespace PCF.API.Modules.Location.Dtos;
using PCF.API.Models;
public class SubDistrictDto
{
    public int Id { get; set; }
    public int DistrictId { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
    public string? Postcode { get; set; }
}

public class CreateSubDistrictDto
{
    public int DistrictId { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
    public string? Postcode { get; set; }
}

public class UpdateSubDistrictDto
{
    public int DistrictId { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
    public string? Postcode { get; set; }
}
