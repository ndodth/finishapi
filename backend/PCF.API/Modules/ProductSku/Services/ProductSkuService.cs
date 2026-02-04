using System.Text.Json;
using PCF.API.Data;
using PCF.API.Modules.ProductSku.Dtos;
using Microsoft.EntityFrameworkCore;
using PCF.API.Exceptions;
using PCF.API.Models;
using PCF.API.Utils;

namespace PCF.API.Modules.ProductSku.Services;

public class ProductSkuService(PCFDbContext context) : IProductSkuService
{
    public async Task<PaginatedProductSkuResponseDto> GetAllProductSkusAsync(int page, int limit, string? keyword,List<string>? productType,string? productId,
        bool? isPurchasable,bool? isProducible, bool? isSellable)
    {
        if (page <= 0) page = 1;

        var query = context.ProductSkus.Where(v => v.DeleteAt == null).AsQueryable();
        if (isPurchasable.HasValue)
        {
            query = query.Where(v => v.IsPurchasable == isPurchasable.Value);
        }

        if (isProducible.HasValue)
        {
            query = query.Where(v => v.IsProducible == isProducible.Value);
        }
        
        if (isSellable.HasValue)
        {
            query = query.Where(v => v.IsSellable == isSellable.Value);
        }
        
        if (!string.IsNullOrEmpty(productId))
        {
            query = query.Where(s => s.ProductId == productId);
        }

        if (productType is { Count: > 0 })
        {
            query = query.Where(s => productType.Contains(s.ProductType));
        }
        
        if (!string.IsNullOrEmpty(keyword))
        {
            keyword = keyword.ToLower();
            query = query.Where(s =>
                s.Id.ToLower().Contains(keyword) ||
                s.SkuCode.ToLower().Contains(keyword) ||
                s.Barcode.ToLower().Contains(keyword) ||
                (s.Name.En != null && s.Name.En.ToLower().Contains(keyword)) ||
                (s.Name.Th != null && s.Name.Th.ToLower().Contains(keyword))
            );
        }

        var total = await query.CountAsync();
        if (limit > 0)
        {
            query = query.Skip((page - 1) * limit).Take(limit);
        }

        var items = await query.AsNoTracking()
            .OrderBy(s => s.SkuCode)
            .Select(s => new ProductSkuDto
            {
                Uom = new UomResDto
                {
                    Id = s.UomId,
                    Name = s.Uom.Name
                },
                Product = new ProductResDto
                {
                    Id = s.ProductId,
                    Name = s.Product.Name
                },
                Id = s.Id,
                ProductId = s.ProductId,
                Description = s.Description,
                Name = s.Name,
                SkuCode = s.SkuCode,
                Barcode = s.Barcode,
                ProductType = s.ProductType,
                VariantAttributes = s.VariantAttributes,
                UomId = s.UomId,
                IsPurchasable = s.IsPurchasable,
                IsProducible = s.IsProducible,
                IsSellable = s.IsSellable,
                IsStockable = s.IsStockable,
                StandardCost = s.StandardCost,
                SellingPrice = s.SellingPrice,
                PurchasePrice = s.PurchasePrice,
                MinOrderQty = s.MinOrderQty,
                ReorderPoint = s.ReorderPoint,
                ProductionLeadTime = s.ProductionLeadTime,
                ShelfLifeDays = s.ShelfLifeDays,
                Active = s.Active,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedBy = s.UpdatedBy,
                ImageUrl = s.ImagePath
            })
            .ToListAsync();
        foreach (var item in items)
        {
            item.ImageUrl = UploadUtils.ToImageUrl(item.ImageUrl);
        }


        var pagination = PaginationHelper.Paginate(total, page, limit);
        pagination.PageTotalItems = items.Count;

        return new PaginatedProductSkuResponseDto
        {
            Data = items,
            Pagination = pagination
        };
    }

    public async Task<ProductSkuDto?> GetProductSkuByIdAsync(string id)
    {
        var sku = await context.ProductSkus.AsNoTracking()
            .Where(s => s.Id == id && s.DeleteAt == null) // Only return active records
            .Select(s => new ProductSkuDto
            {
                Uom = new UomResDto
                {
                    Id = s.UomId,
                    Name = s.Uom.Name
                },
                Product = new ProductResDto
                {
                    Id = s.ProductId,
                    Name = s.Product.Name
                },
                Id = s.Id,
                ProductId = s.ProductId,
                Description = s.Description,
                Name = s.Name,
                SkuCode = s.SkuCode,
                Barcode = s.Barcode,
                ProductType = s.ProductType,
                VariantAttributes = s.VariantAttributes,
                UomId = s.UomId,
                IsPurchasable = s.IsPurchasable,
                IsProducible = s.IsProducible,
                IsSellable = s.IsSellable,
                IsStockable = s.IsStockable,
                StandardCost = s.StandardCost,
                SellingPrice = s.SellingPrice,
                PurchasePrice = s.PurchasePrice,
                MinOrderQty = s.MinOrderQty,
                ReorderPoint = s.ReorderPoint,
                ProductionLeadTime = s.ProductionLeadTime,
                ShelfLifeDays = s.ShelfLifeDays,
                Active = s.Active,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedBy = s.UpdatedBy,
                ImageUrl = s.ImagePath
            })
            .FirstOrDefaultAsync();

        if (sku != null)
        {
            sku.ImageUrl = UploadUtils.ToImageUrl(sku.ImageUrl);
        }

        return sku;
    }

    public async Task<ProductSkuDto> CreateProductSkuAsync(CreateProductSkuDto skuDto)
    {
        if (await context.ProductSkus.AnyAsync(s => s.SkuCode == skuDto.SkuCode && s.DeleteAt == null))
        {
            throw new AppException($"SKU Code '{skuDto.SkuCode}' already exists");
        }
        
        var nameToCheck = string.IsNullOrWhiteSpace(skuDto.Name) ? null : JsonSerializer.Deserialize<MultiLangString>(skuDto.Name);
        
        if (nameToCheck != null) {
            var isDuplicateName = await context.ProductSkus.AnyAsync(v => v.DeleteAt == null && v.ProductId == skuDto.ProductId &&
                ((!string.IsNullOrEmpty(nameToCheck.Th) && v.Name.Th == nameToCheck.Th) || 
                 (!string.IsNullOrEmpty(nameToCheck.En) && v.Name.En == nameToCheck.En)));
                 
            if (isDuplicateName)
            {
               throw new AppException($"Product SKU Name Already Used in this Product");
            }
        }

        string? imageUrl = null;
        if (skuDto.Image != null)
        {
            imageUrl = await UploadUtils.UploadFileAsync(skuDto.Image,"product-sku");
        }
        var name = string.IsNullOrWhiteSpace(skuDto.Name)
            ? null
            : JsonSerializer.Deserialize<MultiLangString>(skuDto.Name);
        
        var description = string.IsNullOrWhiteSpace(skuDto.Description)
            ? null
            : JsonSerializer.Deserialize<MultiLangString>(skuDto.Description);

        var sku = new API.Models.ProductSku
        {
            ProductId = skuDto.ProductId,
            Description = description,
            Name = name ?? new MultiLangString(),
            SkuCode = skuDto.SkuCode,
            Barcode = skuDto.Barcode,
            ProductType = skuDto.ProductType,
            VariantAttributes = skuDto.VariantAttributes,
            UomId = skuDto.UomId,
            IsPurchasable = skuDto.IsPurchasable,
            IsProducible = skuDto.IsProducible,
            IsSellable = skuDto.IsSellable,
            IsStockable = skuDto.IsStockable,
            StandardCost = skuDto.StandardCost,
            SellingPrice = skuDto.SellingPrice,
            PurchasePrice = skuDto.PurchasePrice,
            MinOrderQty = skuDto.MinOrderQty,
            ReorderPoint = skuDto.ReorderPoint,
            ProductionLeadTime = skuDto.ProductionLeadTime,
            ShelfLifeDays = skuDto.ShelfLifeDays,
            Active = skuDto.Active,
            ImagePath = imageUrl,
            ProductSkuUoms = new List<Models.ProductSkuUom>
            {
                new()
                {
                    UomId = skuDto.UomId,
                    RatioToBase = 1,
                    EffectiveFrom = DateTime.UtcNow,
                    IsBaseUom = true,
                    IsDefaultSell = true,
                    Note = null,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = null,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = null
                }
            }
        };

        context.ProductSkus.Add(sku);
        await context.SaveChangesAsync();

        var createdSkuDto = await GetProductSkuByIdAsync(sku.Id);
        if (createdSkuDto == null)
        {
            throw new InternalServerErrorException("Could not retrieve SKU after creation.");
        }
        return createdSkuDto;
    }

    public async Task<ProductSkuDto?> UpdateProductSkuAsync(string id, UpdateProductSkuDto skuDto)
    {
        var sku = await context.ProductSkus.FirstOrDefaultAsync(v => v.Id == id);

        if (sku == null)
        {
            return null;
        }

        if (skuDto.SkuCode != null && sku.SkuCode != skuDto.SkuCode)
        {
            if (await context.ProductSkus.AnyAsync(s => s.SkuCode == skuDto.SkuCode && s.Id != id && s.DeleteAt == null))
            {
                throw new AppException($"SKU Code '{skuDto.SkuCode}' already exists");
            }
        }

        if (skuDto.Name != null) 
        {
             var nameToCheck = string.IsNullOrWhiteSpace(skuDto.Name) ? null : JsonSerializer.Deserialize<MultiLangString>(skuDto.Name);
             if (nameToCheck != null) 
             {
                 var isDuplicateName = await context.ProductSkus.AnyAsync(v => v.DeleteAt == null && v.Id != id && v.ProductId == sku.ProductId &&
                    ((!string.IsNullOrEmpty(nameToCheck.Th) && v.Name.Th == nameToCheck.Th) || 
                     (!string.IsNullOrEmpty(nameToCheck.En) && v.Name.En == nameToCheck.En)));
                     
                 if (isDuplicateName)
                 {
                    throw new AppException($"Product SKU Name Already Used in this Product");
                 }
             }
        }

        if (skuDto.DeleteImage)
        {
            UploadUtils.DeleteFile(sku.ImagePath);
            sku.ImagePath = null;
        }
        if (skuDto.Image != null)
        {
            var imageUrl = await UploadUtils.UploadFileAsync(skuDto.Image,"product-sku");
            UploadUtils.DeleteFile(sku.ImagePath);
            sku.ImagePath = imageUrl;
        }

        if (skuDto.Name != null)
        {
            var name = string.IsNullOrWhiteSpace(skuDto.Name)
                ? null
                : JsonSerializer.Deserialize<MultiLangString>(skuDto.Name);
            sku.Name = name ?? new MultiLangString();
        }

        if (skuDto.Description != null)
        {
            var description = string.IsNullOrWhiteSpace(skuDto.Description) 
                ? null 
                : JsonSerializer.Deserialize<MultiLangString>(skuDto.Description);
            sku.Description = description ?? new MultiLangString();
        }
        if (skuDto.SkuCode != null) sku.SkuCode = skuDto.SkuCode;
        if (skuDto.Barcode != null) sku.Barcode = skuDto.Barcode;
        if (skuDto.ProductType != null) sku.ProductType = skuDto.ProductType;
        if (skuDto.VariantAttributes != null) sku.VariantAttributes = skuDto.VariantAttributes;
        if (skuDto.UomId != null) sku.UomId = skuDto.UomId;
        if (skuDto.IsPurchasable.HasValue) sku.IsPurchasable = skuDto.IsPurchasable.Value;
        if (skuDto.IsProducible.HasValue) sku.IsProducible = skuDto.IsProducible.Value;
        if (skuDto.IsSellable.HasValue) sku.IsSellable = skuDto.IsSellable.Value;
        if (skuDto.IsStockable.HasValue) sku.IsStockable = skuDto.IsStockable.Value;
        if (skuDto.StandardCost.HasValue) sku.StandardCost = skuDto.StandardCost.Value;
        if (skuDto.SellingPrice.HasValue) sku.SellingPrice = skuDto.SellingPrice.Value;
        if (skuDto.PurchasePrice.HasValue) sku.PurchasePrice = skuDto.PurchasePrice.Value;
        if (skuDto.MinOrderQty.HasValue) sku.MinOrderQty = skuDto.MinOrderQty.Value;
        if (skuDto.ReorderPoint.HasValue) sku.ReorderPoint = skuDto.ReorderPoint.Value;
        if (skuDto.ProductionLeadTime.HasValue) sku.ProductionLeadTime = skuDto.ProductionLeadTime.Value;
        if (skuDto.ShelfLifeDays.HasValue) sku.ShelfLifeDays = skuDto.ShelfLifeDays.Value;
        if (skuDto.Active.HasValue) sku.Active = skuDto.Active.Value;
        // UpdatedBy will be set by the interceptor or context
        sku.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        return await GetProductSkuByIdAsync(id);
    }

    public async Task<bool> DeleteProductSkuAsync(string id)
    {
        var sku = await context.ProductSkus.FindAsync(id);
        if (sku == null)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(sku.ImagePath))
        {
            UploadUtils.DeleteFile(sku.ImagePath);
        }
        // Soft delete: toggle the active flag
        sku.Active = false;
        sku.UpdatedAt = DateTime.UtcNow;
        sku.DeleteAt = DateTime.UtcNow;
        
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<List<ProductSkuDto>> GetAllProductSkusNoLimitAsync()
    {
        var items = await context.ProductSkus
            .Where(v => v.Active && v.DeleteAt == null)
            .AsNoTracking()
            .OrderBy(s => s.SkuCode)
            .Select(s => new ProductSkuDto
            {
                Uom = new UomResDto
                {
                    Id = s.UomId,
                    Name = s.Uom.Name
                },
                Product = new ProductResDto
                {
                    Id = s.ProductId,
                    Name = s.Product.Name
                },
                Id = s.Id,
                ProductId = s.ProductId,
                Name = s.Name,
                SkuCode = s.SkuCode,
                Barcode = s.Barcode,
                ProductType = s.ProductType,
                VariantAttributes = s.VariantAttributes,
                UomId = s.UomId,
                Description = s.Description,
                IsPurchasable = s.IsPurchasable,
                IsProducible = s.IsProducible,
                IsSellable = s.IsSellable,
                IsStockable = s.IsStockable,
                StandardCost = s.StandardCost,
                SellingPrice = s.SellingPrice,
                PurchasePrice = s.PurchasePrice,
                MinOrderQty = s.MinOrderQty,
                ReorderPoint = s.ReorderPoint,
                ProductionLeadTime = s.ProductionLeadTime,
                ShelfLifeDays = s.ShelfLifeDays,
                Active = s.Active,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedBy = s.UpdatedBy
            })
            .ToListAsync();

        foreach (var i in items)
        {
            i.ImageUrl = UploadUtils.ToImageUrl(i.ImageUrl);
        }

        return items;
    }

    public async Task<List<string>> GetProductSkuType()
    {
        return await context.ProductSkus.Select(v => v.ProductType).Distinct().ToListAsync();
    }
}