using System.ComponentModel.DataAnnotations;
using PCF.API.Models; // <-- เพิ่มบรรทัดนี้

namespace PCF.API.Modules.Customer.Dtos;

public class CustomerDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public MultiLangString Name { get; set; } = new MultiLangString();
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool Activate { get; set; }
    public List<CustomerBranchDto> Branches { get; set; } = [];
    public string? TaxId { get; set; }
}

public class UpdateCustomerDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public MultiLangString Name { get; set; } = new ();
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool Activate { get; set; }
    public List<UpdateCustomerBranchRequest> Branches { get; set; } = [];
    public string? TaxId { get; set; }
}

