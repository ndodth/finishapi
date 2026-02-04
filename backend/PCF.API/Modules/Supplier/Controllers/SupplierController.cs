using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Supplier.Dtos;
using PCF.API.Modules.Supplier.Services;

namespace PCF.API.Modules.Supplier.Controllers;

[ApiController]
[Route("api/suppliers")]
public class SupplierController(ISupplierService supplierService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAllSuppliers([FromQuery] bool? activeOnly = null)
    {
        try
        {
            var suppliers = await supplierService.GetAllSuppliersAsync(activeOnly);
            return Ok(new { Success = true, Suppliers = suppliers, TotalCount = suppliers.Count });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving suppliers");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetSupplierById(string id, [FromQuery] bool includeProducts)
    {
        try
        {
            var supplier = await supplierService.GetSupplierByIdAsync(id, includeProducts);
            if (supplier == null)
            {
                return NotFound(new { Success = false, Message = $"Supplier with ID '{id}' not found" });
            }
            return Ok(new { Success = true, Supplier = supplier });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving supplier");
        }
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetSuppliersPaged(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? searchTerm = null,
        [FromQuery] bool? activeOnly = null,
        [FromQuery] string locale = "th")
    {
        try
        {
            var result = await supplierService.GetSuppliersPagedAsync(pageNumber, pageSize, searchTerm, activeOnly,locale);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving paged suppliers");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateSupplier([FromBody] CreateSupplierDto dto)
    {
        try
        {
            var userId = User.FindFirst("sub")?.Value;
            var id = await supplierService.CreateSupplierAsync(dto, userId);
            return Ok(new { Success = true, Message = "Supplier created successfully",data = new {id}});
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error creating supplier");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSupplier(string id, [FromBody] UpdateSupplierDto dto)
    {
        try
        {
            var userId = User.FindFirst("sub")?.Value;
            await supplierService.UpdateSupplierAsync(id, dto, userId);
            return Ok(new { Success = true, Message = "Supplier updated successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error updating supplier");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSupplier(string id)
    {
        try
        {
            var userId = User.FindFirst("sub")?.Value;
            await supplierService.DeleteSupplierAsync(id, userId);
            return Ok(new { Success = true, Message = "Supplier deleted successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error deleting supplier");
        }
    }

    [HttpPost("supplier-products")]
    public async Task<IActionResult> CreateSupplierProduct([FromBody] CreateSupplierProductDto dto)
    {
        try
        {
            var userId = "USR-2025120001"; // User.FindFirst("sub")?.Value ?? "SYSTEM";
            await supplierService.CreateSupplierProductAsync(dto, userId);
            return Ok(new { Success = true, Message = "Supplier product created successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error creating supplier product");
        }
    }

    [HttpPost("supplier-products/batch")]
    public async Task<IActionResult> CreateSupplierProductsBatch([FromBody] CreateSupplierProductsBatchDto dto)
    {
        try
        {
            var userId = "USR-2025120001"; // User.FindFirst("sub")?.Value ?? "SYSTEM";
            await supplierService.CreateSupplierProductsBatchAsync(dto, userId);
            return Ok(new { Success = true, Message = "Supplier products created successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error creating supplier products");
        }
    }

    /// <summary>
    /// ตรวจสอบว่า product SKUs มี supplier ผูกอยู่หรือไม่
    /// GET /api/suppliers/supplier-products/check?productSkuIds=PRD-001,PRD-002
    /// </summary>
    [HttpGet("supplier-products/check")]
    public async Task<IActionResult> CheckSupplierProducts([FromQuery] string productSkuIds)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(productSkuIds))
            {
                return BadRequest(new { Success = false, Message = "productSkuIds is required" });
            }

            var skuIdList = productSkuIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                         .Select(s => s.Trim())
                                         .ToList();

            var result = await supplierService.CheckSupplierProductsAsync(skuIdList);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error checking supplier products");
        }
    }
    
    [HttpGet("{supplierId}/products")]
    public async Task<IActionResult> GetSupplierProducts(
        string supplierId, 
        [FromQuery] bool activeOnly = false,
        [FromQuery] string? keyword = null,
        [FromQuery] int? limit = null,
        [FromQuery] int page = 1,
        [FromQuery] string lang = "th"
        )
    {
        try
        {
            var products = await supplierService.GetSupplierProductsBySupplierIdAsync(supplierId, activeOnly, keyword, limit, page, lang);
            return Ok(products);
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving supplier products");
        }
    }
    
    [HttpGet("supplier-product/{id}")]
    public async Task<IActionResult> GetSupplierProductById(string id)
    {
            var product = await supplierService.GetSupplierProductByIdAsync(id);
            if (product == null)
            { 
                return NotFound("Supplier product not found");
            }
            return Ok(new { Success = true, data = product });
    }
    
    [HttpGet("products/sku/{skuId}")]
    public async Task<IActionResult> GetSupplierProductsBySkuId(string skuId)
    {
        try
        {
            var products = await supplierService.GetSupplierProductsByProductSkuIdAsync(skuId);
            return Ok(new { Success = true, Data = products });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving supplier products by SKU");
        }
    }

    [HttpPut("supplier-product/{id}")]
    public async Task<IActionResult> UpdateSupplierProductAsync(string id,[FromBody] UpdateSupplierProductDto dto)
    {
        var userId = User.FindFirst("sub")?.Value;
        await supplierService.UpdateSupplierProductAsync(id,dto,userId);
        return Ok(new { Success = true, Message = "Supplier product updated successfully" });
    }

    [HttpDelete("supplier-product/{id}")]
    public async Task<IActionResult> DeleteSupplierProductAsync(string id)
    {
        var userId = User.FindFirst("sub")?.Value;
        await supplierService.DeleteSupplierProductAsync(id,userId);
        return Ok(new { Success = true, Message = "Supplier product deleted successfully" });
    }
}