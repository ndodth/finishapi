using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Products.Dtos;
using PCF.API.Utils;
using PCF.API.Exceptions;

namespace PCF.API.Modules.Products.Services;

public class ProductService(PCFDbContext context) : IProductService
{
    public async Task<PaginatedProductResponseDto> GetAllProductsAsync(string? keyword, int limit, int page,string locale,string? productType)
    {
        keyword = keyword?.ToLower();
        var query = context.Products.Where(v => v.DeletedAt == null).AsQueryable();

        query = locale == "th" ? query.OrderBy(v => v.Name.Th) : query.OrderBy(v => v.Name.En);

        if (!string.IsNullOrEmpty(productType))
        {
            query = query.Where(v => v.Type == productType);
        }
        
        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(p =>
                p.Code.ToLower().Contains(keyword) ||
                (p.Name.En != null && p.Name.En.ToLower().Contains(keyword)) ||
                (p.Name.Th != null && p.Name.Th.ToLower().Contains(keyword)) ||
                p.ProductSkus.Any(v => v.Name.En != null && v.Name.En.ToLower().Contains(keyword)) ||
                p.ProductSkus.Any(v => v.Name.Th != null && v.Name.Th.ToLower().Contains(keyword)) 
            );
        }

        var total = await query.CountAsync();

        IQueryable<Product> queryResult = query
            .OrderBy(p => p.Name.En).ThenBy(p => p.Name.Th);

        if (limit > 0)
        {
            queryResult = queryResult
                .Skip((page - 1) * limit)
                .Take(limit);
        }

        // Select → DTO
        var items = await queryResult.AsNoTracking()
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                Description = p.Description,
                Active = p.Active,
                CreatedAt = p.CreatedAt,
                ProductType = p.Type
            })
            .ToListAsync();

        // Pagination summary
        var pagination = PaginationHelper.Paginate(total, page, limit);
        pagination.PageTotalItems = items.Count;

        return new PaginatedProductResponseDto
        {
            Data = items,
            Pagination = pagination
        };
    }

    public async Task<ProductDto?> GetProductByIdAsync(string id)
    {
        var product = await context.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        return product == null ? null : MapToProductDto(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        if (await context.Products.AnyAsync(p => p.Code == dto.Code))
        {
            throw new AppException($"Product code '{dto.Code}' already exists");
        }
        
        var duplicateName = await context.Products.AnyAsync(v => v.DeletedAt == null && 
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"Product Name Already Used");
        }

        var product = new Product
        {
            Code = dto.Code,
            Name = dto.Name,
            Description = dto.Description,
            Active = dto.Active,
            Type = dto.ProductType
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        // Reload to get navigation properties
        var createdProduct = await context.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == product.Id);

        if (createdProduct == null) throw new AppException("Failed to retrieve created product.");

        return MapToProductDto(createdProduct);
    }

    public async Task<ProductDto> UpdateProductAsync(string id, UpdateProductDto dto)
    {
        var product = await context.Products.FindAsync(id);
        if (product == null)
        {
            throw new AppException($"Product with ID '{id}' not found", StatusCodes.Status404NotFound);
        }

        if (product.Code != dto.Code && await context.Products.AnyAsync(p => p.Code == dto.Code && p.Id != id))
        {
            throw new AppException($"Product code '{dto.Code}' already exists");
        }
        
        var duplicateName = await context.Products.AnyAsync(v => v.DeletedAt == null && v.Id != id &&
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"Product Name Already Used");
        }

        product.Code = dto.Code;
        product.Name = dto.Name;
        product.Active = dto.Active;
        product.Description = dto.Description;
        product.UpdatedAt = DateTime.UtcNow;
        product.Type = dto.ProductType;

        await context.SaveChangesAsync();

        // Reload to get updated navigation properties
        var updatedProduct = await context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == product.Id);

        if (updatedProduct == null) throw new AppException("Failed to retrieve updated product.");

        return MapToProductDto(updatedProduct);
    }

    public async Task DeleteProductAsync(string id)
    {
        var product = await context.Products.FirstOrDefaultAsync(v => v.Id == id);
        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID '{id}' not found");
        }
        var used = await context.ProductSkus.AnyAsync(p => p.ProductId == id);
        if (used)
        {
            product.DeletedAt = DateTime.UtcNow;
            product.UpdatedAt = DateTime.UtcNow;
            product.Active = false;
            
            var productSkus = await context.ProductSkus.Where(p => p.ProductId == id).ToListAsync();
            foreach (var productSku in productSkus)
            {
                productSku.Active = false;
                productSku.UpdatedAt = DateTime.UtcNow;
            }
        }
        else
        {
            context.Products.Remove(product);
        }

        await context.SaveChangesAsync();
    }

    private static ProductDto MapToProductDto(Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Code = product.Code,
            Name = product.Name,
            Active = product.Active,
            Description = product.Description,
            ProductType = product.Type
        };
    }
    
    public async Task<List<string>> GetProductTypesAsync()
    {
        return (await context.Products.Where(v => v.Type != null).Select(p => p.Type).Distinct().ToListAsync())!;
    }
}
