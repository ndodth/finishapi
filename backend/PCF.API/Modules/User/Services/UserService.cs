using PCF.API.Data;
using PCF.API.Modules.User.Dto;
using Microsoft.EntityFrameworkCore;
using PCF.API.Models;
using PCF.API.Utils;
using PCF.API.Exceptions;

namespace PCF.API.Modules.User.Services;

public class UserService(PCFDbContext context) : IUserService
{
    public async Task<PaginatedUserResponseDto> GetAllUsersAsync(int page, int limit, string? keyword,string lang = "th")
    {
        if (limit <= 0) limit = 10;
        if (page <= 0) page = 1;

        keyword = keyword?.ToLower();
        var query = context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .AsQueryable().AsNoTracking();

        if (!string.IsNullOrEmpty(keyword))
        {
            keyword = keyword.ToLower();

            query = query.Where(u =>
     u.Username.ToLower().Contains(keyword) ||
     (u.FirstName != null &&
      (
          u.FirstName +
          (u.LastName != null ? " " + u.LastName : "")
      ).ToLower().Contains(keyword)
     ) ||
     // (u.LastName != null && u.LastName.ToLower().Contains(keyword)) ||
     (u.Phone != null && u.Phone.ToLower().Contains(keyword)) ||
     u.Id.ToLower().Contains(keyword) ||                // เพิ่มค้นด้วยรหัสผู้ใช้
     u.Email.ToLower().Contains(keyword) // เพิ่มค้นด้วย email
 );
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderBy(u => u.Username)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Phone = u.Phone,
                Active = u.Active,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt ?? u.CreatedAt,
                Roles = u.UserRoles.Select(ur => new RoleDto
                {
                    Id = ur.Role.Id,
                    Name = ur.Role.Name,
                    DisplayName = ur.Role.DisplayName
                }).ToList()
            })
            .ToListAsync();


        var pagination = PaginationHelper.Paginate(total, page, limit);
        pagination.PageTotalItems = items.Count;

        return new PaginatedUserResponseDto
        {
            Data = items,
            Pagination = pagination
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(string id)
    {
        var user = await context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Where(u => u.Id == id)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Phone = u.Phone,
                Active = u.Active,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt ?? u.CreatedAt,
                Roles = u.UserRoles.Select(ur => new RoleDto
                {
                    Id = ur.Role.Id,
                    Name = ur.Role.Name
                }).ToList()
            })
            .FirstOrDefaultAsync();

        return user;
    }

    public async Task<UserDto> CreateUserAsync(CreateUserDto userDto)
    {
        if (!string.IsNullOrEmpty(userDto.Email))
        {
            var exitsEmail = await context.Users.AnyAsync(u => u.Email == userDto.Email && u.Active);
            if (exitsEmail)
            {
                throw new AppException("Email already exists.");
            }
        }

        if (!string.IsNullOrEmpty(userDto.Username))
        {
            var exitsName = await context.Users.AnyAsync(u => u.Username == userDto.Username && u.Active);
            if (exitsName)
            {
                throw new AppException("Username already exists.");
            }
        }
        var user = new API.Models.User
        {
            Username = userDto.Username,
            Email = userDto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(userDto.Password),
            FirstName = userDto.FirstName,
            LastName = userDto.LastName,
            Phone = userDto.Phone,
            Active = userDto.Active,
        };

        if (userDto.RoleIds.Count != 0)
        {
            foreach (var roleId in userDto.RoleIds)
            {
                var role = await context.Roles.FindAsync(roleId);
                if (role != null)
                {
                    user.UserRoles.Add(new UserRole { RoleId = role.Id });
                }
            }
        }

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var createdUserDto = await GetUserByIdAsync(user.Id);
        if (createdUserDto == null)
        {
            throw new AppException("Could not retrieve user after creation.");
        }
        return createdUserDto;
    }

    public async Task<UserDto?> UpdateUserAsync(string id, UpdateUserDto userDto)
    {
        var user = await context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return null;
        }

        if (userDto.Email != null && user.Email != userDto.Email && !string.IsNullOrEmpty(userDto.Email))
        {
            var exitsEmail = await context.Users.AnyAsync(u => u.Email == userDto.Email && u.Active && u.Id != id);
            if (exitsEmail)
            {
                throw new AppException("Email already exists.");
            }
        }

        if (userDto.Email != null) user.Email = userDto.Email;
        if (userDto.FirstName != null) user.FirstName = userDto.FirstName;
        if (userDto.LastName != null) user.LastName = userDto.LastName;
        if (userDto.Phone != null) user.Phone = userDto.Phone;
        if (userDto.Active.HasValue) user.Active = userDto.Active.Value;

        if (userDto.RoleIds != null)
        {
            user.UserRoles.Clear();
            foreach (var roleId in userDto.RoleIds)
            {
                var role = await context.Roles.FindAsync(roleId);
                if (role != null)
                {
                    user.UserRoles.Add(new UserRole { RoleId = role.Id });
                }
            }
        }

        user.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        return await GetUserByIdAsync(id);
    }

    public async Task<bool> DeleteUserAsync(string id)
    {
        var user = await context.Users.FindAsync(id);
        if (user == null)
        {
            return false;
        }

        context.Users.Remove(user);
        await context.SaveChangesAsync();
        return true;
    }
}