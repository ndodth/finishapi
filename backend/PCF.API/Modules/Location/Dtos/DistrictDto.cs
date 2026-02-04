namespace PCF.API.Modules.Location.Dtos;
using System.ComponentModel.DataAnnotations;
using PCF.API.Models; // <-- เพิ่มบรรทัดนี้

public class DistrictDto
{
    public int Id { get; set; }
    public int ProvinceId { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
}

public class CreateDistrictDto
{
    public int ProvinceId { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
}

public class UpdateDistrictDto
{
    public int ProvinceId { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
}
