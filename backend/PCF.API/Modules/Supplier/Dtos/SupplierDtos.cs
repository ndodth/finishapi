using PCF.API.Models;
using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Modules.Supplier.Dtos;

public class PagingSupplierProductResDto
{
    public bool Success { get; set; } = true;
    public Pagination Pagination { get; set; } = new();
    public List<SupplierProductDto> Data { get; set; } = new();
}

public class UpdateSupplierProductDto
{
    public string Id { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;
    public string UomId { get; set; } = null!;
    public decimal Price { get; set; }
    public string? Currency { get; set; }
    public int? LeadTimeDays { get; set; }
    public decimal? MinOrderQty { get; set; }
    public bool? Active { get; set; }
    public MultiLangString? SupplierProductName { get; set; }
    public string? SupplierProductCode { get; set; }
    public string? Notes { get; set; }
}
public class SupplierDto
{
    public string Id { get; set; } = null!;
    public string Code { get; set; } = null!;
    public MultiLangString Name { get; set; } = null!;
    public string? ContactPerson { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Address { get; set; }
    public string? TaxId { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Currency { get; set; }
    public string? Notes { get; set; }
    public decimal? Rating { get; set; }
    public bool Active { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public List<SupplierProductDto> SupplierProduct { get; set; } = new();
}


public record CreateSupplierDto(
    string Code,
    MultiLangString Name,
    string? ContactPerson,
    string? ContactPhone,
    string? ContactEmail,
    string? Address,
    string? TaxId,
    string? PaymentTerms,
    string? Currency,
    string? Notes,
    decimal? Rating,
    bool? Active,
    List<CreateSupplierProductItemDto>? SupplierProducts
);

public record UpdateSupplierDto(
    string Id,
    string Code,
    MultiLangString Name,
    string? ContactPerson,
    string? ContactPhone,
    string? ContactEmail,
    string? Address,
    string? TaxId,
    string? PaymentTerms,
    string? Currency,
    string? Notes,
    decimal? Rating,
    bool Active,
    List<CreateSupplierProductItemDto>? SupplierProducts
);

public class PagedResult<T>
{
    public bool Success { get; set; } = true;
    public string? Message { get; set; }
    public List<T> Suppliers { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}

public class SupplierProductDto
{
    public string Id { get; set; } = null!;
    public string SupplierId { get; set; } = null!;
    public string ProductId { get; set; } = null!;
    public string ProductCode { get; set; } = null!;
    public MultiLangString ProductName { get; set; } = null!;
    public string UomId { get; set; } = null!;
    public string UomCode { get; set; } = null!;
    public MultiLangString UomName { get; set; } = null!;
    public decimal Price { get; set; }
    public string? Currency { get; set; }
    public int? LeadTimeDays { get; set; }
    public decimal? MinOrderQty { get; set; }
    public bool? Active { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public MultiLangString? SupplierProductName { get; set; }
    public string? SupplierProductCode { get; set; }
    public string? Notes { get; set; }
}

// For adding supplier product from Product Wizard
public record CreateSupplierProductDto(
    string supplierId,
    string productId,
    decimal unitPrice,
    string? currency,
    int? leadTimeDays,
    int? minimumOrderQuantity,
    bool? isPreferred,
    string uomId
);

// For creating supplier with products (original)
public record CreateSupplierProductItemDto(
    string ProductSkuId,
    string UomId,
    decimal Price,
    string? Currency,
    int LeadTimeDays,
    decimal MinOrderQty,
    bool IsPreferred,
    MultiLangString? SupplierProductName,
    string? SupplierProductCode
)
{
    public string? Notes { get; set; }
}

// For batch creating supplier products
public record SupplierProductAssignmentDto(
    string ProductSkuId,
    string SupplierId,
    decimal UnitPrice,
    string UomId
);

public record CreateSupplierProductsBatchDto(
    List<SupplierProductAssignmentDto> Assignments
);

/// <summary>
/// ผลลัพธ์การตรวจสอบว่า product SKUs มี supplier ผูกอยู่หรือไม่
/// </summary>
public class SupplierProductCheckResultDto
{
    public bool Success { get; set; } = true;
    public List<AssignedProductDto> Assigned { get; set; } = new();
    public List<MissingProductDto> Missing { get; set; } = new();
}

public class AssignedProductDto
{
    public string ProductSkuId { get; set; } = null!;
    public string ProductSkuCode { get; set; } = null!;
    public MultiLangString ProductName { get; set; } = null!;
    public string SupplierId { get; set; } = null!;
    public string SupplierName { get; set; } = null!;
    public string UomId { get; set; } = null!;
}

public class MissingProductDto
{
    public string ProductSkuId { get; set; } = null!;
    public string ProductSkuCode { get; set; } = null!;
    public MultiLangString ProductName { get; set; } = null!;
}
