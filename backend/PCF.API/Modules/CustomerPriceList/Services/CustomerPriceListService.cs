using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.CustomerPriceList.Dtos;
using CustomerPriceListEntity = PCF.API.Models.CustomerPriceList;

namespace PCF.API.Modules.CustomerPriceList.Services;

public class CustomerPriceListService(PCFDbContext context) : ICustomerPriceListService
{
    public async Task<List<CustomerPriceListDto>> GetAllAsync()
    {
        return await context.CustomerPriceLists
            .AsNoTracking()
            .OrderBy(c => c.CustomerId)
            .ThenBy(c => c.PriceListId)
            .Select(Project())
            .ToListAsync();
    }

    public async Task<CustomerPriceListDto?> GetByIdAsync(string id)
    {
        return await context.CustomerPriceLists
            .Where(c => c.Id == id)
            .Select(Project())
            .FirstOrDefaultAsync();
    }

    public async Task<CustomerPriceListDto> CreateAsync(CustomerPriceListDto dto)
    {
        var entity = new CustomerPriceListEntity
        {
            CustomerId = dto.CustomerId,
            PriceListId = dto.PriceListId,
            Active = dto.Active
        };

        context.CustomerPriceLists.Add(entity);
        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<CustomerPriceListDto?> UpdateAsync(string id, CustomerPriceListDto dto)
    {
        var entity = await context.CustomerPriceLists.FindAsync(id);
        if (entity == null)
        {
            return null;
        }

        entity.CustomerId = dto.CustomerId;
        entity.PriceListId = dto.PriceListId;
        entity.Active = dto.Active;

        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var entity = await context.CustomerPriceLists.FindAsync(id);
        if (entity == null)
        {
            return false;
        }

        context.CustomerPriceLists.Remove(entity);
        await context.SaveChangesAsync();
        return true;
    }

    private static Expression<Func<CustomerPriceListEntity, CustomerPriceListDto>> Project()
    {
        return entity => new CustomerPriceListDto
        {
            Id = entity.Id,
            CustomerId = entity.CustomerId,
            PriceListId = entity.PriceListId,
            Active = entity.Active
        };
    }
}
