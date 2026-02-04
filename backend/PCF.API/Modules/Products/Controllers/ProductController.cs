using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.Products.Dtos;
using PCF.API.Modules.Products.Services;

namespace PCF.API.Modules.Products.Controllers;

[ApiController]
[Route("api/products")]
public class ProductController(IProductService productService) : ControllerBase
{
    [HttpGet("product-type")]
    public async Task<IActionResult> GetProductType()
    {
        var result = await productService.GetProductTypesAsync();
        return Ok(new {data = result, success = true});
    }

    [HttpGet]
    public async Task<IActionResult> GetAllProducts([FromQuery] string? keyword,[FromQuery] int limit, [FromQuery] int page = 1,[FromQuery] string locale = "th",string? productType = null)
    {
        try
        {
            var products = await productService.GetAllProductsAsync(keyword,limit,page,locale,productType);
            return Ok(products);
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving products");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetProductById(string id)
    {
        try
        {
            var product = await productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound(new { Success = false, Message = $"Product with ID '{id}' not found" });
            }
            return Ok(new { Success = true, Product = product });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error retrieving product");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductDto dto)
    {
        try
        {
            var product = await productService.CreateProductAsync(dto);
            return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, new { Success = true, Message = "Product created successfully", Product = product });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error creating product");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(string id, [FromBody] UpdateProductDto dto)
    {
        try
        {
            var product = await productService.UpdateProductAsync(id, dto);
            return Ok(new { Success = true, Message = "Product updated successfully", Product = product });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error updating product");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(string id)
    {
        try
        {
            await productService.DeleteProductAsync(id);
            return Ok(new { Success = true, Message = "Product deleted successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { Success = false, ex.Message });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500, title: "Error deleting product");
        }
    }
}
