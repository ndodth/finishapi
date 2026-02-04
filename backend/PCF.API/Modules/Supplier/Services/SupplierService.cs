using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Supplier.Dtos;
using PCF.API.Utils;
using PCF.API.Exceptions;

namespace PCF.API.Modules.Supplier.Services;

public class SupplierService(PCFDbContext context) : ISupplierService
{
    public async Task<string> CreateSupplierAsync(CreateSupplierDto dto, string? createdBy)
    {
        if (await context.Suppliers.AnyAsync(s => s.Code == dto.Code))
        {
            throw new AppException($"Supplier code '{dto.Code}' already exists");
        }
        
        var duplicateName = await context.Suppliers.AnyAsync(v => v.DeletedAt == null && 
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"Supplier Name Already Used");
        }

        var supplier = new Models.Supplier
        {
            Code = dto.Code,
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            ContactPhone = dto.ContactPhone,
            ContactEmail = dto.ContactEmail,
            Address = dto.Address,
            TaxId = dto.TaxId,
            PaymentTerms = dto.PaymentTerms,
            Currency = dto.Currency,
            Notes = dto.Notes,
            Active = dto.Active ?? true,
            Rating = dto.Rating,
            CreatedBy = createdBy,
            UpdatedBy = createdBy
        };
        if (dto.SupplierProducts != null)
        {
            supplier.SupplierProducts = dto.SupplierProducts.Select(v => new SupplierProduct
            {
                ProductSkuId = v.ProductSkuId,
                SupplierProductCode = v.SupplierProductCode,
                SupplierProductName = v.SupplierProductName,
                UomId = v.UomId,
                UnitPrice = v.Price,
                Currency = v.Currency,
                MinOrderQty = v.MinOrderQty,
                LeadTimeDays = v.LeadTimeDays,
                IsPreferred = v.IsPreferred,
                Active = true,
                EffectiveFrom = DateTime.UtcNow,
                EffectiveTo = null,
                Notes = v.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = createdBy,
            }).ToList();
        }

        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();
        return supplier.Id;
    }

    public async Task UpdateSupplierAsync(string id, UpdateSupplierDto dto, string? updatedBy)
    {
        var supplier = await context.Suppliers.Include(v => v.SupplierProducts).FirstOrDefaultAsync(v => v.Id == id);
        if (supplier == null)
        {
            throw new AppException($"Supplier with ID '{id}' not found", StatusCodes.Status404NotFound);
        }

        if (supplier.Code != dto.Code && await context.Suppliers.AnyAsync(s => s.Code == dto.Code && s.Id != id))
        {
            throw new AppException($"Supplier code '{dto.Code}' already exists");
        }
        
        var duplicateName = await context.Suppliers.AnyAsync(v => v.DeletedAt == null && v.Id != id &&
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"Supplier Name Already Used");
        }


        if (dto.SupplierProducts != null)
        {
            context.SupplierProducts.RemoveRange(supplier.SupplierProducts);

            supplier.SupplierProducts = dto.SupplierProducts.Select(v => new SupplierProduct
            {
                ProductSkuId = v.ProductSkuId,
                SupplierProductCode = v.SupplierProductCode,
                SupplierProductName = v.SupplierProductName,
                UomId = v.UomId,
                UnitPrice = v.Price,
                Currency = v.Currency,
                MinOrderQty = v.MinOrderQty,
                LeadTimeDays = v.LeadTimeDays,
                IsPreferred = v.IsPreferred,
                Active = true,
                EffectiveFrom = DateTime.UtcNow,
                EffectiveTo = null,
                Notes = v.Notes,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = updatedBy
            }).ToList();
        }
        

        supplier.Code = dto.Code;
        supplier.Name = dto.Name;
        supplier.ContactPerson = dto.ContactPerson;
        supplier.ContactPhone = dto.ContactPhone;
        supplier.ContactEmail = dto.ContactEmail;
        supplier.Address = dto.Address;
        supplier.TaxId = dto.TaxId;
        supplier.PaymentTerms = dto.PaymentTerms;
        supplier.Currency = dto.Currency;
        supplier.Notes = dto.Notes;
        supplier.Rating = dto.Rating;
        supplier.Active = dto.Active;
        supplier.UpdatedBy = updatedBy;
        supplier.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

    }

    public async Task DeleteSupplierAsync(string id, string? deletedBy)
    {
        var supplier = await context.Suppliers.FindAsync(id);
        if (supplier == null)
        {
            throw new InvalidOperationException($"Supplier with ID '{id}' not found");
        }

        supplier.Active = false;
        supplier.DeletedAt = DateTime.UtcNow;
        supplier.UpdatedBy = deletedBy;
        supplier.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
    }

    public async Task<SupplierDto?> GetSupplierByIdAsync(string id, bool includeProducts)
    {
        var query = context.Suppliers.AsQueryable();

        if (includeProducts)
        {
            query = query.Include(s => s.SupplierProducts)
                         .ThenInclude(sp => sp.ProductSku)
                         .Include(s => s.SupplierProducts)
                         .ThenInclude(sp => sp.Uom);
        }

        var supplier = await query
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        return supplier == null ? null : MapToSupplierDto(supplier);
    }

    public async Task<List<SupplierDto>> GetAllSuppliersAsync(bool? activeOnly)
    {
        var query = context.Suppliers.Where(v => v.DeletedAt == null);

        if (activeOnly.HasValue)
        {
            query = query.Where(s => s.Active == activeOnly.Value);
        }

        var suppliers = await query
            .AsNoTracking()
            .OrderBy(s => s.Name.Th)
            .ToListAsync();

        return suppliers.Select(MapToSupplierDto).ToList();
    }

    public async Task<PagedResult<SupplierDto>> GetSuppliersPagedAsync(
    int pageNumber,
    int pageSize,
    string? searchTerm,
    bool? activeOnly,
    string lang)
    {
        lang = lang.ToLower();

        var query = context.Suppliers.Where(v => v.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm}%";

            var supplierIdsFromProduct = context.SupplierProducts
                .Where(sp =>
                    lang == "th"
                        ? sp.ProductSku.Name.Th != null && EF.Functions.ILike(sp.ProductSku.Name.Th, pattern)
                        : sp.ProductSku.Name.En != null && EF.Functions.ILike(sp.ProductSku.Name.En, pattern)
                )
                .Select(sp => sp.SupplierId);

            query = query.Where(s =>
                (s.Name.Th != null && EF.Functions.ILike(s.Name.Th, pattern)) ||
                (s.Name.En != null && EF.Functions.ILike(s.Name.En, pattern)) ||
                EF.Functions.ILike(s.Code, pattern) ||
                (s.ContactPerson != null && EF.Functions.ILike(s.ContactPerson, pattern)) ||
                (s.ContactPhone != null && EF.Functions.ILike(s.ContactPhone, pattern)) ||
                supplierIdsFromProduct.Contains(s.Id)
            );
        }

        if (activeOnly.HasValue)
        {
            query = query.Where(s => s.Active == activeOnly.Value);
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        query = lang == "en"
            ? query.OrderBy(s => s.Name.En)
            : query.OrderBy(s => s.Name.Th);

        var suppliers = await query.AsNoTracking()
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<SupplierDto>
        {
            Suppliers = suppliers.Select(MapToSupplierDto).ToList(),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalPages = totalPages,
            HasNextPage = pageNumber < totalPages,
            HasPreviousPage = pageNumber > 1
        };
    }

    
    // ----- SUPPLIER PRODUCT ----- //
    public async Task CreateSupplierProductAsync(CreateSupplierProductDto dto, string? createdBy)
    {
        // Validate supplier exists
        if (!await context.Suppliers.AnyAsync(s => s.Id == dto.supplierId))
        {
            throw new InvalidOperationException($"Supplier with ID '{dto.supplierId}' not found");
        }
        
        // Validate product exists
        if (!await context.ProductSkus.AnyAsync(p => p.Id == dto.productId))
        {
            throw new InvalidOperationException($"Product with ID '{dto.productId}' not found");
        }

        // Check for duplicate (allow multiple entries per product-supplier for different prices/dates)
        var existing = await context.SupplierProducts
            .Where(sp => sp.SupplierId == dto.supplierId && sp.ProductSkuId == dto.productId && sp.Active == true)
            .FirstOrDefaultAsync();
        
        if (existing != null)
        {
            // Update existing instead of creating new
            existing.UnitPrice = dto.unitPrice;
            existing.Currency = dto.currency ?? existing.Currency;
            existing.LeadTimeDays = dto.leadTimeDays ?? existing.LeadTimeDays;
            existing.MinOrderQty = dto.minimumOrderQuantity ?? existing.MinOrderQty;
            existing.IsPreferred = dto.isPreferred ?? existing.IsPreferred;
            existing.UpdatedBy = createdBy;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            // Create new supplier product
            var supplierProduct = new SupplierProduct
            {
                SupplierId = dto.supplierId,
                ProductSkuId = dto.productId,
                UnitPrice = dto.unitPrice,
                Currency = dto.currency ?? "THB",
                LeadTimeDays = dto.leadTimeDays ?? 7,
                MinOrderQty = dto.minimumOrderQuantity ?? 1,
                IsPreferred = dto.isPreferred ?? false,
                UomId = dto.uomId,
                Active = true,
                EffectiveFrom = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = createdBy
            };

            context.SupplierProducts.Add(supplierProduct);
        }
        
        await context.SaveChangesAsync();
    }

    public async Task CreateSupplierProductsBatchAsync(CreateSupplierProductsBatchDto dto, string? createdBy)
    {
        if (dto.Assignments == null || dto.Assignments.Count == 0)
        {
            throw new InvalidOperationException("Assignments list cannot be empty");
        }

        var supplierIds = dto.Assignments.Select(a => a.SupplierId).Distinct().ToList();
        var productIds = dto.Assignments.Select(a => a.ProductSkuId).Distinct().ToList();
        var uomIds = dto.Assignments.Select(a => a.UomId).Distinct().ToList();

        // Validate suppliers exist
        var existingSuppliers = await context.Suppliers
            .Where(s => supplierIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();
        var missingSuppliers = supplierIds.Except(existingSuppliers).ToList();
        if (missingSuppliers.Any())
        {
            throw new InvalidOperationException($"Suppliers not found: {string.Join(", ", missingSuppliers)}");
        }

        // Validate products exist
        var existingProducts = await context.ProductSkus
            .Where(p => productIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();
        var missingProducts = productIds.Except(existingProducts).ToList();
        if (missingProducts.Any())
        {
            throw new InvalidOperationException($"Products not found: {string.Join(", ", missingProducts)}");
        }

        // Validate UOMs exist
        var existingUoms = await context.UOMs
            .Where(u => uomIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync();
        var missingUoms = uomIds.Except(existingUoms).ToList();
        if (missingUoms.Any())
        {
            throw new InvalidOperationException($"UOMs not found: {string.Join(", ", missingUoms)}");
        }

        // Get existing supplier products to avoid duplicates
        var existingSupplierProducts = await context.SupplierProducts
            .Where(sp => productIds.Contains(sp.ProductSkuId) 
                      && supplierIds.Contains(sp.SupplierId) 
                      && sp.Active == true)
            .ToListAsync();

        foreach (var assignment in dto.Assignments)
        {
            var existing = existingSupplierProducts
                .FirstOrDefault(sp => sp.SupplierId == assignment.SupplierId 
                                   && sp.ProductSkuId == assignment.ProductSkuId
                                   && sp.UomId == assignment.UomId);

            if (existing != null)
            {
                // Update existing
                existing.UnitPrice = assignment.UnitPrice;
                existing.UpdatedBy = createdBy;
                existing.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                // Create new
                var supplierProduct = new SupplierProduct
                {
                    SupplierId = assignment.SupplierId,
                    ProductSkuId = assignment.ProductSkuId,
                    UomId = assignment.UomId,
                    UnitPrice = assignment.UnitPrice,
                    Currency = "THB",
                    LeadTimeDays = 7,
                    MinOrderQty = 1,
                    IsPreferred = false,
                    Active = true,
                    EffectiveFrom = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = createdBy,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = createdBy
                };

                context.SupplierProducts.Add(supplierProduct);
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task<PagingSupplierProductResDto> GetSupplierProductsBySupplierIdAsync(
        string supplierId, bool activeOnly,string? keyword, int? limit, int page = 1,
        string lang = "th"
        )
    {
        var query = context.SupplierProducts
            .Include(sp => sp.ProductSku)
            .Include(sp => sp.Uom)
            .Where(sp => sp.SupplierId == supplierId);

        if (activeOnly)
        {
            query = query.Where(sp => sp.Active == true);
        }
        
        if (!string.IsNullOrEmpty(keyword))
        {
            keyword = keyword.ToLower();
        
            query = query.Where(v =>
                v.ProductSku.SkuCode.ToLower().Contains(keyword) ||
                v.Id.ToLower().Contains(keyword) ||
                (
                    lang == "en"
                        ? v.ProductSku.Name.En != null && v.ProductSku.Name.En.ToLower().Contains(keyword)
                        : v.ProductSku.Name.Th != null && v.ProductSku.Name.Th.ToLower().Contains(keyword)
                )
            );
        
        }
        
        var totalCount = await query.CountAsync();
        var pagination = PaginationHelper.Paginate(totalCount, page, limit ?? 0);
        query = lang == "en" ? query.OrderBy(sp => sp.ProductSku.Name.En) : query.OrderBy(sp => sp.ProductSku.Name.Th);
        
        if (limit.HasValue)
        {
            query = query.Skip((page - 1) * limit.Value).Take(limit.Value);
        }
        
        var supplierProducts = await query
            .AsNoTracking()
            .Select(v => new SupplierProductDto
            {
                SupplierProductName = v.SupplierProductName,
                SupplierProductCode = v.SupplierProductCode,
                Id = v.Id,
                SupplierId = v.SupplierId,
                ProductId = v.ProductSkuId,
                ProductCode = v.ProductSku.SkuCode,
                ProductName = v.ProductSku.Name,
                UomId = v.UomId,
                UomCode = v.Uom.Code,
                UomName = v.Uom.Name,
                Price = v.UnitPrice ?? 0,
                Currency = v.Currency,
                LeadTimeDays = v.LeadTimeDays ?? 0,
                MinOrderQty = v.MinOrderQty ?? 0,
                Active = v.Active,
                Notes = v.Notes,
                CreatedAt = v.CreatedAt,
                UpdatedAt = v.UpdatedAt ?? v.CreatedAt
            })
            .ToListAsync();
        
        var data = supplierProducts.ToList();
        return new PagingSupplierProductResDto
        {
            Data = data,
            Pagination = pagination
        };
    }
    
    public async Task<SupplierProductDto?> GetSupplierProductByIdAsync(string id)
    {
        var supplierProduct = await context.SupplierProducts
            .Include(sp => sp.ProductSku)
            .Include(sp => sp.Uom)
            .FirstOrDefaultAsync(sp => sp.Id == id);

        return supplierProduct == null ? null : MapToSupplierProductDto(supplierProduct);
    }
    
    public async Task UpdateSupplierProductAsync(string id, UpdateSupplierProductDto dto, string? updatedBy)
    {
        var supplierProduct = await context.SupplierProducts
            .FirstOrDefaultAsync(sp => sp.Id == id);

        if (supplierProduct == null)
        {
            throw new InvalidOperationException($"Supplier product with ID '{id}' not found");
        }

        supplierProduct.Notes = dto.Notes;
        supplierProduct.SupplierProductName = dto.SupplierProductName;
        supplierProduct.SupplierProductCode = dto.SupplierProductCode;
        supplierProduct.ProductSkuId = dto.ProductSkuId;
        supplierProduct.UomId = dto.UomId;
        supplierProduct.UnitPrice = dto.Price;
        supplierProduct.Currency = dto.Currency;
        supplierProduct.LeadTimeDays = dto.LeadTimeDays;
        supplierProduct.MinOrderQty = dto.MinOrderQty;
        supplierProduct.Active = dto.Active;
        supplierProduct.UpdatedAt = DateTime.UtcNow;
        supplierProduct.UpdatedBy = updatedBy;

        await context.SaveChangesAsync();
    }
    
    public async Task DeleteSupplierProductAsync(string id,string? deletedBy)
    {
        var supplierProduct = await context.SupplierProducts
            .FirstOrDefaultAsync(sp => sp.Id == id);

        if (supplierProduct == null)
        {
            throw new InvalidOperationException($"Supplier product with ID '{id}' not found");
        }

        supplierProduct.Active = false;
        supplierProduct.DeletedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
    }

    private SupplierDto MapToSupplierDto(Models.Supplier supplier)
    {
        return new SupplierDto
        {
            Id = supplier.Id,
            Code = supplier.Code,
            Name = supplier.Name,
            ContactPerson = supplier.ContactPerson,
            ContactPhone = supplier.ContactPhone,
            ContactEmail = supplier.ContactEmail,
            Address = supplier.Address,
            TaxId = supplier.TaxId,
            PaymentTerms = supplier.PaymentTerms,
            Currency = supplier.Currency,
            Notes = supplier.Notes,
            Rating = supplier.Rating,
            Active = supplier.Active,
            CreatedAt = supplier.CreatedAt,
            UpdatedAt = supplier.UpdatedAt,
            CreatedBy = supplier.CreatedBy,
            UpdatedBy = supplier.UpdatedBy,
            SupplierProduct = supplier.SupplierProducts.OrderBy(v => v.Id).Select(MapToSupplierProductDto).ToList()
        };
    }

    private SupplierProductDto MapToSupplierProductDto(SupplierProduct supplierProduct)
    {
        return new SupplierProductDto
        {
            Id = supplierProduct.Id,
            Notes = supplierProduct.Notes,
            SupplierProductName = supplierProduct.SupplierProductName,
            SupplierProductCode = supplierProduct.SupplierProductCode,
            SupplierId = supplierProduct.SupplierId,
            ProductId = supplierProduct.ProductSkuId,
            ProductCode = supplierProduct.ProductSku.SkuCode,
            ProductName = supplierProduct.ProductSku.Name,
            UomId = supplierProduct.UomId,
            UomCode = supplierProduct.Uom.Code,
            UomName = supplierProduct.Uom.Name,
            Price = supplierProduct.UnitPrice.GetValueOrDefault(),
            Currency = supplierProduct.Currency,
            LeadTimeDays = supplierProduct.LeadTimeDays.GetValueOrDefault(),
            MinOrderQty = supplierProduct.MinOrderQty.GetValueOrDefault(),
            Active = supplierProduct.Active,
            CreatedAt = supplierProduct.CreatedAt,
            UpdatedAt = supplierProduct.UpdatedAt.GetValueOrDefault()
        };
    }

    /// <summary>
    /// ตรวจสอบว่า product SKUs มี supplier ผูกอยู่หรือไม่
    /// </summary>
    public async Task<SupplierProductCheckResultDto> CheckSupplierProductsAsync(List<string> productSkuIds)
    {
        var result = new SupplierProductCheckResultDto();

        if (productSkuIds == null || productSkuIds.Count == 0)
        {
            return result;
        }

        // Get all product SKUs info
        var productSkus = await context.ProductSkus
            .AsNoTracking()
            .Where(p => productSkuIds.Contains(p.Id))
            .Select(p => new { p.Id, p.SkuCode, p.Name, p.UomId })
            .ToListAsync();

        // Get all supplier products for these SKUs (active, preferred first)
        var supplierProducts = await context.SupplierProducts
            .AsNoTracking()
            .Include(sp => sp.Supplier)
            .Where(sp => productSkuIds.Contains(sp.ProductSkuId) 
                       && sp.Active == true 
                       && (sp.DeletedAt == null))
            .OrderByDescending(sp => sp.IsPreferred)
            .ThenBy(sp => sp.CreatedAt)
            .ToListAsync();

        // Group by ProductSkuId to get first (preferred) supplier
        var supplierByProduct = supplierProducts
            .GroupBy(sp => sp.ProductSkuId)
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var productSkuId in productSkuIds)
        {
            var product = productSkus.FirstOrDefault(p => p.Id == productSkuId);
            if (product == null) continue;

            if (supplierByProduct.TryGetValue(productSkuId, out var sp))
            {
                // Has supplier assigned
                result.Assigned.Add(new AssignedProductDto
                {
                    ProductSkuId = productSkuId,
                    ProductSkuCode = product.SkuCode,
                    ProductName = product.Name,
                    SupplierId = sp.SupplierId,
                    SupplierName = sp.Supplier?.Name?.Th ?? sp.Supplier?.Name?.En ?? sp.SupplierId,
                    UomId = sp.UomId ?? product.UomId
                });
            }
            else
            {
                // Missing supplier
                result.Missing.Add(new MissingProductDto
                {
                    ProductSkuId = productSkuId,
                    ProductSkuCode = product.SkuCode,
                    ProductName = product.Name
                });
            }
        }

        return result;
    }

    public async Task<List<SupplierProductDto>> GetSupplierProductsByProductSkuIdAsync(string productSkuId)
    {
        return await context.SupplierProducts
            .AsNoTracking()
            .Include(sp => sp.ProductSku)
            .Include(sp => sp.Uom)
            .Where(sp => sp.ProductSkuId == productSkuId && sp.DeletedAt == null && sp.Active == true)
            .Select(v => new SupplierProductDto
            {
                SupplierProductName = v.SupplierProductName,
                SupplierProductCode = v.SupplierProductCode,
                Id = v.Id,
                SupplierId = v.SupplierId,
                ProductId = v.ProductSkuId,
                ProductCode = v.ProductSku.SkuCode,
                ProductName = v.ProductSku.Name,
                UomId = v.UomId,
                UomCode = v.Uom.Code,
                UomName = v.Uom.Name,
                Price = v.UnitPrice ?? 0,
                Currency = v.Currency,
                LeadTimeDays = v.LeadTimeDays ?? 0,
                MinOrderQty = v.MinOrderQty ?? 0,
                Active = v.Active,
                Notes = v.Notes,
                CreatedAt = v.CreatedAt,
                UpdatedAt = v.UpdatedAt ?? v.CreatedAt
            })
            .ToListAsync();
    }
}
