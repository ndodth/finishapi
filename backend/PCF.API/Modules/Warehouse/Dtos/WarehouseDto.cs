using PCF.API.Models;

namespace PCF.API.Modules.Warehouse.Dtos;

public class WarehouseDto
{
    public required string Id { get; set; }
    public required string Code { get; set; }
    public required MultiLangString Name { get; set; }
    public string? WarehouseType { get; set; }
    public bool Active { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class GetAllWarehousesResponse
{
    public required List<WarehouseDto> Warehouses { get; set; }
}

public class CreateWarehouseRequest
{
    public required string Code { get; set; }
    public required MultiLangString Name { get; set; }
    public bool? Active { get; set; }
    public required string CreatedBy { get; set; }
}

public class UpdateWarehouseRequest
{
    public string? Code { get; set; }
    public MultiLangString? Name { get; set; }
    public bool? Active { get; set; }
    public string? UpdatedBy { get; set; }
}
