using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Models;
using PCF.API.Modules.Customer.Dtos;
using Newtonsoft.Json;

namespace PCF.API.Modules.Customer.Services;

public class CustomerBranchService : ICustomerBranchService
{
    private readonly PCFDbContext _context;

    public CustomerBranchService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<List<CustomerBranchDto>> GetAllAsync()
    {
        var branches = await _context.CustomerBranches
            .AsNoTracking()
            .Where(x => x.Active && x.DeletedAt == null)
            .OrderBy(x => x.Name.Th) // <--- แก้ตรงนี้
            .Select(x => new CustomerBranchDto
            {
                Id = x.Id,
                Code = x.Code,
                CustomerId = x.CustomerId,
                ContactPerson = x.ContactPerson,
                Name = x.Name,
                Active = x.Active,
                ProvinceId = x.ProvinceId,
                DistrictId = x.DistrictId,
                SubDistrictId = x.SubDistrictId,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();

        return branches;
    }

    public async Task<List<CustomerBranchDto>> GetByCustomerIdAsync(string customerId)
    {
        var branches = await _context.CustomerBranches
            .AsNoTracking()
            .Where(x => x.CustomerId == customerId && x.Active && x.DeletedAt == null)
            .OrderBy(x => x.Name.Th) // <--- แก้ตรงนี้
            .Select(x => new CustomerBranchDto
            {
                Id = x.Id,
                CustomerId = x.CustomerId,
                Name = x.Name,
                Active = x.Active,
                ContactPerson = x.ContactPerson,
                ProvinceId = x.ProvinceId,
                DistrictId = x.DistrictId,
                SubDistrictId = x.SubDistrictId,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();

        return branches;
    }

    public async Task<CustomerBranchDto?> GetByIdAsync(string id)
    {
        var branch = await _context.CustomerBranches
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CustomerBranchDto
            {
                Id = x.Id,
                CustomerId = x.CustomerId,
                Name = x.Name,
                Active = x.Active,
                ContactPerson = x.ContactPerson,
                ProvinceId = x.ProvinceId,
                DistrictId = x.DistrictId,
                SubDistrictId = x.SubDistrictId,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .FirstOrDefaultAsync();

        return branch;
    }

    public async Task<CustomerBranchDto> CreateAsync(CreateCustomerBranchRequest request)
    {
        // ตรวจสอบว่า Customer มีอยู่และ active
        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.Active && c.DeletedAt == null);

        if (customer == null)
            throw new InvalidOperationException($"Cannot create branch: Customer '{request.CustomerId}' does not exist or is not active.");

        var branch = new CustomerBranch
        {
            CustomerId = request.CustomerId, // *** แก้ตรงนี้ - เพิ่ม CustomerId ***
            Code = request.Code,
            Name = request.Name,
            ContactPerson = request.ContactPerson,
            ProvinceId = request.ProvinceId,
            DistrictId = request.DistrictId,
            SubDistrictId = request.SubDistrictId,
            Active = true,
            // WarehouseId = request.WarehouseId,
        };

        _context.CustomerBranches.Add(branch);
        await _context.SaveChangesAsync();

        return new CustomerBranchDto
        {
            Id = branch.Id,
            CustomerId = branch.CustomerId,
            Name = branch.Name,
            Active = branch.Active,
            ContactPerson = branch.ContactPerson,
            ProvinceId = branch.ProvinceId,
            DistrictId = branch.DistrictId,
            SubDistrictId = branch.SubDistrictId,
            CreatedAt = branch.CreatedAt,
            UpdatedAt = branch.UpdatedAt
        };
    }

    public async Task<CustomerBranchDto?> UpdateAsync(string id, UpdateCustomerBranchRequest request)
    {
        var branch = await _context.CustomerBranches.FindAsync(id);
        if (branch == null) return null;

        // Soft delete logic - ต้องทำก่อนเพื่อเปลี่ยน code ก่อน update fields อื่น
        if (request.Active.HasValue && !request.Active.Value)
        {
            // กำลัง soft delete - เปลี่ยน code เพื่อไม่ให้ซ้ำ
            branch.Code = branch.Code + "_deleted_" + DateTime.UtcNow.Ticks;
            branch.Active = false;
            branch.DeletedAt = request.DeletedAt ?? DateTime.UtcNow;
        }
        else
        {
            // Normal update - อัปเดตค่าตามปกติ
            if (request.CustomerId != null) branch.CustomerId = request.CustomerId;
            if (request.Name != null) branch.Name = request.Name;
            if (request.ContactPerson != null) branch.ContactPerson = request.ContactPerson;
            if (request.ProvinceId.HasValue) branch.ProvinceId = request.ProvinceId;
            if (request.DistrictId.HasValue) branch.DistrictId = request.DistrictId;
            if (request.SubDistrictId.HasValue) branch.SubDistrictId = request.SubDistrictId;
            if (request.Code != null) branch.Code = request.Code;
            
            if (request.Active.HasValue)
            {
                branch.Active = request.Active.Value;
                if (branch.Active)
                    branch.DeletedAt = null;
            }
        } 

        if (request.UpdatedBy != null)
            branch.UpdatedBy = request.UpdatedBy;

        branch.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new CustomerBranchDto
        {
            Id = branch.Id,
            CustomerId = branch.CustomerId,
            Name = branch.Name,
            Active = branch.Active,
            ContactPerson = branch.ContactPerson,
            ProvinceId = branch.ProvinceId,
            DistrictId = branch.DistrictId,
            SubDistrictId = branch.SubDistrictId,
            CreatedAt = branch.CreatedAt,
            UpdatedAt = branch.UpdatedAt,
            DeletedAt = branch.DeletedAt
        };
    }

    public async Task<CustomerBranchDto?> ToggleActiveAsync(string id)
    {
        var branch = await _context.CustomerBranches.FindAsync(id);
        if (branch == null) return null;

        branch.Active = !branch.Active;
        branch.DeletedAt = branch.Active ? null : DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new CustomerBranchDto
        {
            Id = branch.Id,
            CustomerId = branch.CustomerId,
            Name = branch.Name,
            Active = branch.Active,
            ContactPerson = branch.ContactPerson,
            ProvinceId = branch.ProvinceId,
            DistrictId = branch.DistrictId,
            SubDistrictId = branch.SubDistrictId,
            CreatedAt = branch.CreatedAt,
            UpdatedAt = branch.UpdatedAt
        };
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var branch = await _context.CustomerBranches.FindAsync(id);
        if (branch == null) return false;

        _context.CustomerBranches.Remove(branch);
        await _context.SaveChangesAsync();
        return true;
    }
}
