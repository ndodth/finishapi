namespace PCF.API.Modules.Customer.Dtos;

using PCF.API.Models;
using PCF.API.Modules.GlobalDto.cs;
public class CustomerBranchDto
{
    public string Id { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public MultiLangString Name { get; set; } = new MultiLangString();
    public bool Active { get; set; }
    public string? ContactPerson { get; set; }
    // public string? WarehouseId { get; set; }
    public string? Region { get; set; }
    public int? ProvinceId { get; set; }
    public int? DistrictId { get; set; }
    public int? SubDistrictId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? Phone { get; set; }
    public int? GeographyId { get; set; }
    public string? TaxId { get; set; }
}

public class CreateCustomerBranchRequest
{
    public string CustomerId { get; set; } = string.Empty;
    public MultiLangString Name { get; set; } = new MultiLangString();
    public string Code { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public int? ProvinceId { get; set; }
    public int? DistrictId { get; set; }
    public int? SubDistrictId { get; set; }

}

public class UpdateCustomerBranchRequest
{
    public string? Id { get; set; }
    public string? CustomerId { get; set; }
    public MultiLangString Name { get; set; } = new MultiLangString();
    public required string Code { get; set; }
    public string? ContactPerson { get; set; }
    public int? ProvinceId { get; set; }
    public bool? Active { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public int? DistrictId { get; set; }
    public int? SubDistrictId { get; set; }
    public string Action { get; set; } = "";
    public string? Phone { get; set; }
    public string? Region { get; set; }
    public string? ZipCode { get; set; }
    public string? TaxId { get; set; }
    public string? CustomerType { get; set; }
    public decimal? CreditLimit { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Email { get; set; }
    public int? GeographyId { get; set; }
}
