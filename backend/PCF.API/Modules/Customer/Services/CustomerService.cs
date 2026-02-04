using PCF.API.Data;
using CustomerEntity = PCF.API.Models.Customer;
using PCF.API.Modules.Customer.Dtos;
using Microsoft.EntityFrameworkCore;
using PCF.API.Exceptions;
using PCF.API.Models;

namespace PCF.API.Modules.Customer.Services;

public class CustomerService(PCFDbContext context) : ICustomerService
{
    public async Task<List<CustomerDto>> GetAllAsync()
    {
        return await context.Customers
            .AsNoTracking()
            .Where(v => v.DeletedAt == null)
            .OrderBy(x => x.Code) 
            .Select(c => new CustomerDto
            {
                Id = c.Id,
                Code = c.Code,
                Name = c.Name,
                Activate = c.Active,
                TaxId = c.TaxId
            })
            .ToListAsync();
    }

    public async Task<CustomerDto?> GetByIdAsync(string id)
    {
        var c = await context.Customers.Include(customer => customer.CustomerBranches).FirstOrDefaultAsync(v => v.Id == id);
        if (c == null) return null;
        return new CustomerDto
        {
            Id = c.Id,
            Code = c.Code,
            Name = c.Name,
            Activate = c.Active,
            TaxId = c.TaxId,
            Branches = c.CustomerBranches.Where(v => v.DeletedAt == null).Select(v => new CustomerBranchDto
            {
                Id = v.Id,
                Code = v.Code,
                Name = v.Name,
                Active = v.Active,
                ContactPerson = v.ContactPerson,
                Region = v.Region,
                ProvinceId = v.ProvinceId,
                DistrictId = v.DistrictId,
                SubDistrictId = v.SubDistrictId,
                GeographyId = v.GeographyId,
                Phone = v.Phone,
                TaxId = v.TaxId
            }).ToList()
        };
    }

    public async Task<CustomerDto> CreateAsync(CustomerDto dto)
    {
        var customerExits = await context.Customers.AnyAsync(v => v.DeletedAt == null && v.Code == dto.Code);
        if (customerExits)
        {
            throw new AppException($"{dto.Code} This Customer Code Already Used");
        }
        
        var duplicateName = await context.Customers.AnyAsync(v => v.DeletedAt == null && 
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"Customer Name Already Used");
        }

        var entity = new CustomerEntity
        {
            Code = dto.Code,
            Name = dto.Name,
            Active = dto.Activate,
            TaxId = dto.TaxId,
            CustomerBranches = dto.Branches.Select(v => new CustomerBranch
            {
                Id = v.Id,
                Code = v.Code,
                Name = v.Name,
                Phone = v.Phone,
                Active = v.Active,
                GeographyId = v.GeographyId,
                ProvinceId = v.ProvinceId,
                DistrictId = v.DistrictId,
                SubDistrictId = v.SubDistrictId,
                Region = v.Region,
                TaxId = v.TaxId,
                UpdatedAt = DateTime.UtcNow
            }).ToList()
        };
        context.Customers.Add(entity);
        await context.SaveChangesAsync();
        dto.Id = entity.Id;
        return dto;
    }

    public async Task<UpdateCustomerDto?> UpdateAsync(string id, UpdateCustomerDto dto,string? empId)
    {
        var c = await context.Customers
            .Include(x => x.CustomerBranches)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (c == null)
            return null;

        if (c.Code != dto.Code)
        {
            var codeExists = await context.Customers.AnyAsync(v => v.DeletedAt == null && v.Code == dto.Code);
            if (codeExists)
            {
                throw new AppException($"{dto.Code} This Customer Code Already Used");
            }
        }
        
        var duplicateName = await context.Customers.AnyAsync(v => v.DeletedAt == null && 
            ((!string.IsNullOrEmpty(dto.Name.Th) && v.Name.Th == dto.Name.Th) || 
             (!string.IsNullOrEmpty(dto.Name.En) && v.Name.En == dto.Name.En)));
             
        if (duplicateName)
        {
            throw new AppException($"Customer Name Already Used");
        }

        c.Code = dto.Code;
        c.Name = dto.Name;
        c.Active = dto.Activate;
        c.TaxId = dto.TaxId;

        foreach (var branchDto in dto.Branches)
        {
            switch (branchDto.Action)
            {
                case "update":
                {
                    var branch = c.CustomerBranches
                        .FirstOrDefault(b => b.Id == branchDto.Id);

                    if (branch == null)
                        throw new Exception($"Branch {branchDto.Id} not found");
                    branch.Code = branchDto.Code;
                    branch.Phone = branchDto.Phone;
                    branch.Name = branchDto.Name;
                    branch.GeographyId = branchDto.GeographyId;
                    branch.ProvinceId = branchDto.ProvinceId;
                    branch.DistrictId = branchDto.DistrictId;
                    branch.SubDistrictId = branchDto.SubDistrictId;
                    branch.TaxId = branchDto.TaxId;

                    branch.Region = branchDto.Region;
                    branch.Zipcode = branchDto.ZipCode;

                    branch.TaxId = branchDto.TaxId;
                    branch.CustomerType = branchDto.CustomerType;
                    branch.CreditLimit = branchDto.CreditLimit;
                    branch.PaymentTerms = branchDto.PaymentTerms;
                    branch.Email = branchDto.Email;
                    branch.UpdatedAt = DateTime.UtcNow;
                    branch.UpdatedBy = empId;

                    
                    break;
                }

                case "delete":
                {
                    var branch = c.CustomerBranches
                        .FirstOrDefault(b => b.Id == branchDto.Id);

                    if (branch != null)
                        branch.DeletedAt = DateTime.UtcNow;

                    break;
                }

                case "create":
                {
                    var newBranch = new CustomerBranch
                    {
                        Code = branchDto.Code,
                        Phone = branchDto.Phone,
                        Name = branchDto.Name,
                        GeographyId = branchDto.GeographyId,
                        ProvinceId = branchDto.ProvinceId,
                        DistrictId = branchDto.DistrictId,
                        SubDistrictId = branchDto.SubDistrictId,
                        UpdatedAt = DateTime.UtcNow,
                        UpdatedBy = empId,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = empId,
                        Region = branchDto.Region,
                        Zipcode = branchDto.ZipCode,
                        Active = true,
                        
                        TaxId = branchDto.TaxId,
                        CustomerType = branchDto.CustomerType,
                        CreditLimit = branchDto.CreditLimit,
                        PaymentTerms = branchDto.PaymentTerms,
                        Email = branchDto.Email,
                    };

                    c.CustomerBranches.Add(newBranch);
                    break;
                }
            }
        }

        await context.SaveChangesAsync();

        dto.Id = c.Id;
        return dto;

    }

    public async Task<bool> DeleteAsync(string id)
    {
        var c = await context.Customers.FindAsync(id);
        if (c == null) return false;
        context.Customers.Remove(c);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<CustomerDto?> ToggleActiveAsync(string id)
    {
        var c = await context.Customers.FindAsync(id);
        if (c == null) return null;

        c.Active = !c.Active;
        if (!c.Active)
            c.DeletedAt = DateTime.UtcNow;
        else
            c.DeletedAt = null;

        await context.SaveChangesAsync();

        return new CustomerDto
        {
            Id = c.Id,
            Code = c.Code,
            Name = c.Name,
            Activate = c.Active
        };
    }
}
