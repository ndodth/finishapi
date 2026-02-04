using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.ProductSku.Dtos;
using PCF.API.Modules.ProductSku.Services;

namespace PCF.API.Modules.ProductSku.Controllers;

[ApiController]
[Route("api/product-skus")]
public class ProductSkuController(IProductSkuService service) : ControllerBase
{
    [HttpGet("product-type")]
    public async Task<IActionResult> GetProductType()
    {
        var result = await service.GetProductSkuType();
        return Ok(new {data = result, success = true});
    }
    
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1, 
        [FromQuery] int limit = 10, 
        [FromQuery] string? keyword = null,
        [FromQuery] List<string>? productType = null,
        [FromQuery] string? productId = null,
        [FromQuery] bool? isPurchasable = null,
        [FromQuery] bool? isProducible = null,
        [FromQuery] bool? isSellable = null
        )
    {
        var result = await service.GetAllProductSkusAsync(page, limit, keyword,productType,productId,isPurchasable, isProducible, isSellable);
        return Ok(result);
    }

    [HttpGet("all")]
    public async Task<IActionResult> GetAllProductSkusNoLimit()
    {
        var skus = await service.GetAllProductSkusNoLimitAsync();
        return Ok(new { data = skus });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var item = await service.GetProductSkuByIdAsync(id);
        if (item == null)
        {
            return NotFound();
        }
        return Ok(new {data = item});
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] CreateProductSkuDto itemDto)
    {
        var item = await service.CreateProductSkuAsync(itemDto);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromForm] UpdateProductSkuDto itemDto)
    {
        var item = await service.UpdateProductSkuAsync(id, itemDto);
        if (item == null)
        {
            return NotFound();
        }
        return Ok(new {data = item});
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var success = await service.DeleteProductSkuAsync(id);
        if (!success)
        {
            return NotFound();
        }
        return NoContent();
    }
}