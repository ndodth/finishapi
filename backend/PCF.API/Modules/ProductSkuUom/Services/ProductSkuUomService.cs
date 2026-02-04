#nullable enable
using PCF.API.Data;
using PCF.API.Modules.ProductSkuUom.Dto;
using Microsoft.EntityFrameworkCore;
using PCF.API.Utils;

namespace PCF.API.Modules.ProductSkuUom.Services;

public class ProductSkuUomService(PCFDbContext context) : IProductSkuUomService
{
    public async Task<List<ProductSkuUomDto>> GetUomByProductSkuIdAsync(string productSkuId)
    {
        var res = await context.ProductSkuUoms.AsNoTracking()
            .Where(v => v.ProductSkuId == productSkuId)
            .OrderBy(v => v.Id)
            .Select(v => new ProductSkuUomDto
            {
                Id = v.UomId,
                Name = v.Uom.Name,
                Code = v.Uom.Code,
                RatioToBase = v.RatioToBase,
                Note = v.Note,
                IsBaseUom = v.IsBaseUom ?? false,
                IsDefaultSell = v.IsDefaultSell,
            })
            .ToListAsync();

        return res;
    }

    // NEW: GET /api/product-sku-uom
    public async Task<PaginatedProductSkuUomResponseDto> GetAllProductSkuUomsAsync(
        string? keyword,
        string? productSkuId,
        int limit,
        int page,
        string locale)
    {
        keyword = keyword?.ToLower();

        // ✅ Default filter: เฉพาะ SKU ที่ active=true และ product_type=FINISHED_GOOD, SEMI_FINISHED
        var query = context.ProductSkuUoms
            .Where(x => x.ProductSku.Active == true &&
                        x.ProductSku.ProductType == "FINISHED_GOOD" &&
                        x.ProductSku.IsSellable == true)
            .AsQueryable();

        // Optional filter: productSkuId
        if (!string.IsNullOrEmpty(productSkuId))
        {
            query = query.Where(x => x.ProductSkuId == productSkuId);
        }

        // Keyword search (คล้าย Products module)
        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(x =>
                x.ProductSkuId.ToLower().Contains(keyword) ||
                (x.ProductSku.Name.En != null && x.ProductSku.Name.En.ToLower().Contains(keyword)) ||
                (x.ProductSku.Name.Th != null && x.ProductSku.Name.Th.ToLower().Contains(keyword)) ||
                x.Uom.Code.ToLower().Contains(keyword) ||
                (x.Uom.Name.En != null && x.Uom.Name.En.ToLower().Contains(keyword)) ||
                (x.Uom.Name.Th != null && x.Uom.Name.Th.ToLower().Contains(keyword))
            );
        }

        // Sort ตาม locale
        query = locale == "th"
            ? query.OrderBy(x => x.ProductSku.Name.Th).ThenBy(x => x.Uom.Name.Th)
            : query.OrderBy(x => x.ProductSku.Name.En).ThenBy(x => x.Uom.Name.En);

        var total = await query.CountAsync();

        if (limit > 0)
        {
            query = query.Skip((page - 1) * limit).Take(limit);
        }

        var items = await query.AsNoTracking()
            .Select(x => new ProductSkuUomRowDto
            {
                Id = x.Id,

                ProductSkuId = x.ProductSkuId,
                ProductSkuName = x.ProductSku.Name,

                UomId = x.UomId,
                UomName = x.Uom.Name,
                UomCode = x.Uom.Code,

                RatioToBase = x.RatioToBase,
                Note = x.Note,
                IsBaseUom = x.IsBaseUom ?? false,
                IsDefaultSell = x.IsDefaultSell,

                EffectiveFrom = x.EffectiveFrom,
                EffectiveTo = x.EffectiveTo
            })
            .ToListAsync();

        var pagination = PaginationHelper.Paginate(total, page, limit);
        pagination.PageTotalItems = items.Count;

        return new PaginatedProductSkuUomResponseDto
        {
            Data = items,
            Pagination = pagination
        };
    }

    public async Task UpdateProductSkuUomAsync(string productSkuId, List<UpdateProductSkuUomDto> productSkuUoms, string UserId)
    {
        var productSku = await context.ProductSkus.FirstOrDefaultAsync(v => v.Id == productSkuId);
        if (productSku == null) return;
        context.ProductSkuUoms.RemoveRange(context.ProductSkuUoms.Where(v => v.ProductSkuId == productSkuId));

        var productSkuUomList = productSkuUoms.Select(v => new Models.ProductSkuUom
        {
            ProductSkuId = productSkuId,
            UomId = v.Id,
            RatioToBase = v.RatioToBase,
            Note = v.Note,
            IsBaseUom = v.IsBaseUom,
            IsDefaultSell = v.IsDefaultSell,
            CreatedBy = UserId,
            UpdatedBy = UserId
        }).ToList();

        foreach (var item in productSkuUomList)
        {
            if (item.IsBaseUom == true && item.UomId != productSku.UomId)
            {
                productSku.UomId = item.UomId;
            }
            context.ProductSkuUoms.Add(item);
            await context.SaveChangesAsync();
        }
    }
}
