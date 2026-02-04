
using Microsoft.EntityFrameworkCore;
using PCF.API.Modules.Auth.Dtos;
using PCF.API.Models;

namespace PCF.API.Modules.Auth.Services;

public class AuthService(
    IAuthDbContext context,
    IPasswordHasher passwordHasher,
    IJwtService jwtService,
    IPermissionService permissionService,
    IAuditService auditService,
    IRefreshTokenHasher tokenHasher)
    : IAuthService
{
    private const int MaxFailedAttempts = 10;
    private const int LockoutMinutes = 30;

    public async Task<AuthResponseDto> LoginAsync(LoginDto loginDto, string ipAddress, string userAgent, string? deviceInfo)
    {
        var user = await context.Users
            .FirstOrDefaultAsync(u => u.Username == loginDto.LoginKey || u.Email == loginDto.LoginKey);

        if (user == null)
        {
            await auditService.LogLoginAsync(null, loginDto.LoginKey, false, ipAddress, deviceInfo, "User not found");
            throw new UnauthorizedAccessException("Invalid username or password");
        }

        if (user.LockedUntil.HasValue && user.LockedUntil.Value > DateTime.UtcNow)
        {
            var remainingMinutes = (int)(user.LockedUntil.Value - DateTime.UtcNow).TotalMinutes + 1;
            await auditService.LogLoginAsync(user.Id, user.Username, false, ipAddress, deviceInfo, "Account is locked");
            throw new UnauthorizedAccessException($"Account is locked. Please try again in {remainingMinutes} minutes.");
        }

        if (!user.Active)
        {
            await auditService.LogLoginAsync(user.Id, user.Username, false, ipAddress, deviceInfo, "Account is inactive");
            throw new UnauthorizedAccessException("Account is inactive. Please contact administrator.");
        }

        if (!passwordHasher.VerifyPassword(loginDto.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockedUntil = DateTime.UtcNow.AddMinutes(LockoutMinutes);
            }
            await context.SaveChangesAsync();
            await auditService.LogLoginAsync(user.Id, user.Username, false, ipAddress, deviceInfo, "Invalid password");
                
            var attemptsRemaining = MaxFailedAttempts - user.FailedLoginAttempts;
            if (attemptsRemaining > 0)
            {
                throw new UnauthorizedAccessException($"Invalid username or password. {attemptsRemaining} attempts remaining.");
            }
            else
            {
                throw new UnauthorizedAccessException($"Account has been locked for {LockoutMinutes} minutes due to too many failed login attempts.");
            }
        }

        user.FailedLoginAttempts = 0;
        user.LockedUntil = null;
        user.LastLoginAt = DateTime.UtcNow;
            
        var permissions = await permissionService.GetUserPermissionsAsync(user.Id);
        var roles = await permissionService.GetUserRolesAsync(user.Id);

        var accessToken = jwtService.GenerateAccessToken(user.Id, user.Username, roles, permissions);
        var refreshToken = jwtService.GenerateRefreshToken();
        var refreshTokenHash = tokenHasher.HashToken(refreshToken);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress,
            DeviceInfo = deviceInfo
        };
        context.RefreshTokens.Add(refreshTokenEntity);
        await context.SaveChangesAsync();

        var savedToken = await context.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.Token == refreshTokenHash)
            .OrderByDescending(rt => rt.CreatedAt)
            .FirstOrDefaultAsync();

        if (savedToken == null || string.IsNullOrEmpty(savedToken.Id))
        {
            throw new InvalidOperationException($"Failed to retrieve refresh token ID for user {user.Id}");
        }

        var session = new LoginSession
        {
            UserId = user.Id,
            SessionToken = Guid.NewGuid().ToString(),
            RefreshTokenId = savedToken.Id,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            DeviceInfo = deviceInfo,
            StartedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            Active = true
        };
        context.LoginSessions.Add(session);
            
        await context.SaveChangesAsync();
            
        await auditService.LogLoginAsync(user.Id, user.Username, true, ipAddress, deviceInfo, session.SessionToken, userAgent);

        return new AuthResponseDto
        {
            Success = true,
            Message = "Login successful",
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = 3600,
            User = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Phone = user.Phone,
                Active = user.Active,
                EmailVerified = user.EmailVerified,
                ThemePreference = user.ThemePreference,
                Roles = roles,
                Permissions = permissions
            }
        };
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto registerDto, string ipAddress, string userAgent, string? deviceInfo,string? userId){
        if (string.IsNullOrWhiteSpace(registerDto.Username))
            throw new ArgumentException("Username is required");
        if (string.IsNullOrWhiteSpace(registerDto.Email))
            throw new ArgumentException("Email is required");
        if (string.IsNullOrWhiteSpace(registerDto.Password))
            throw new ArgumentException("Password is required");
        if (registerDto.Password != registerDto.ConfirmPassword)
            throw new ArgumentException("Passwords do not match");

        if (await context.Users.AnyAsync(u => u.Username == registerDto.Username && u.Active))
            throw new InvalidOperationException("Username already exists");
        if (await context.Users.AnyAsync(u => u.Email == registerDto.Email && u.Active))
            throw new InvalidOperationException("Email already exists");
        if (!await context.Roles.AnyAsync(v => v.Active && v.Id == registerDto.Role))
            throw new InvalidOperationException("Role not found");

        var passwordHash = passwordHasher.HashPassword(registerDto.Password);

        var user = new Models.User
        {
            Username = registerDto.Username,
            Email = registerDto.Email,
            PasswordHash = passwordHash,
            FirstName = registerDto.FirstName,
            LastName = registerDto.LastName,
            Phone = registerDto.Phone,
            EmailVerified = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            UserRoles = registerDto.Role == null ? [] : new List<UserRole>
            {
                new()
                {
                    RoleId = registerDto.Role,
                    AssignedAt = DateTime.UtcNow
                }
            },
            UserProductionLines = registerDto.ProductionLines.Select(v => new UserProductionLine
            {
                ProductionLineId = v,
                Active = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                UpdatedBy = userId,
                UpdatedAt = DateTime.UtcNow
            }).ToList()
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        // var viewerRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Viewer");
        // if (viewerRole != null)
        // {
        //     var userRole = new UserRole
        //     {
        //         UserId = user.Id,
        //         RoleId = viewerRole.Id,
        //         AssignedAt = DateTime.UtcNow
        //     };
        //     context.UserRoles.Add(userRole);
        //     await context.SaveChangesAsync();
        // }

        await auditService.LogActivityAsync(
            user.Id, user.Username, "User.Register", "User", user.Id, "CREATE",
            null, new { username = user.Username, email = user.Email }, ipAddress, userAgent);

        var permissions = await permissionService.GetUserPermissionsAsync(user.Id);
        var roles = await permissionService.GetUserRolesAsync(user.Id);

        var accessToken = jwtService.GenerateAccessToken(user.Id, user.Username, roles, permissions);
        var refreshToken = jwtService.GenerateRefreshToken();
        var refreshTokenHash = tokenHasher.HashToken(refreshToken);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress,
            DeviceInfo = deviceInfo
        };
        context.RefreshTokens.Add(refreshTokenEntity);
        await context.SaveChangesAsync();

        var savedToken = await context.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.Token == refreshTokenHash)
            .OrderByDescending(rt => rt.CreatedAt)
            .FirstOrDefaultAsync();

        if (savedToken == null || string.IsNullOrEmpty(savedToken.Id))
        {
            throw new InvalidOperationException($"Failed to retrieve refresh token ID for user {user.Id}");
        }

        var session = new LoginSession
        {
            UserId = user.Id,
            SessionToken = Guid.NewGuid().ToString(),
            RefreshTokenId = savedToken.Id,
            StartedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            Active = true,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            DeviceInfo = deviceInfo
        };
        context.LoginSessions.Add(session);
        await context.SaveChangesAsync();

        return new AuthResponseDto
        {
            Success = true,
            Message = "Registration successful. Please verify your email.",
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = 3600,
            User = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Phone = user.Phone,
                Active = user.Active,
                EmailVerified = user.EmailVerified,
                Roles = roles,
                Permissions = permissions
            }
        };
    }

    public async Task LogoutAsync(string refreshToken, string userId, string ipAddress)
    {
        var refreshTokenHash = tokenHasher.HashToken(refreshToken);

        var refreshTokenEntity = await context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == refreshTokenHash && rt.UserId == userId);

        if (refreshTokenEntity == null)
        {
            throw new InvalidOperationException("Invalid refresh token");
        }

        var session = await context.LoginSessions
            .FirstOrDefaultAsync(s => s.RefreshTokenId == refreshTokenEntity.Id && s.UserId == userId);

        if (session != null)
        {
            session.Active = false;
            session.LastActivityAt = DateTime.UtcNow;

            var loginHistory = await context.LoginHistories
                .FirstOrDefaultAsync(lh => lh.SessionToken == session.SessionToken && lh.UserId == userId);

            if (loginHistory != null)
            {
                loginHistory.LogoutAt = DateTime.UtcNow;
            }
        }

        refreshTokenEntity.RevokedAt = DateTime.UtcNow;
        refreshTokenEntity.RevokedByIp = ipAddress;
            
        await context.SaveChangesAsync();

        await auditService.LogLogoutAsync(userId, session?.SessionToken ?? "unknown", ipAddress);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken, string ipAddress, string? deviceInfo)
    {
        var hashedToken = tokenHasher.HashToken(refreshToken);

        var refreshTokenEntity = await context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == hashedToken);

        if (refreshTokenEntity == null)
        {
            throw new InvalidOperationException("Invalid refresh token");
        }

        if (refreshTokenEntity.ExpiresAt <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("Refresh token has expired");
        }

        if (refreshTokenEntity.RevokedAt.HasValue)
        {
            throw new InvalidOperationException("Refresh token has been revoked");
        }

        if (!refreshTokenEntity.User.Active)
        {
            throw new InvalidOperationException("User account is inactive");
        }

        var permissions = await permissionService.GetUserPermissionsAsync(refreshTokenEntity.UserId);
        var roles = await permissionService.GetUserRolesAsync(refreshTokenEntity.UserId);

        var newAccessToken = jwtService.GenerateAccessToken(
            refreshTokenEntity.User.Id,
            refreshTokenEntity.User.Username,
            roles,
            permissions
        );

        var newRefreshToken = jwtService.GenerateRefreshToken();
        var newRefreshTokenHash = tokenHasher.HashToken(newRefreshToken);

        refreshTokenEntity.RevokedAt = DateTime.UtcNow;
        refreshTokenEntity.RevokedByIp = ipAddress;
        refreshTokenEntity.ReplacedByToken = newRefreshTokenHash;

        var newRefreshTokenEntity = new RefreshToken
        {
            UserId = refreshTokenEntity.UserId,
            Token = newRefreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress,
            DeviceInfo = deviceInfo
        };

        context.RefreshTokens.Add(newRefreshTokenEntity);
        await context.SaveChangesAsync();

        return new AuthResponseDto
        {
            Success = true,
            Message = "Token refreshed successfully",
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresIn = 3600,
            User = new UserDto
            {
                Id = refreshTokenEntity.User.Id,
                Username = refreshTokenEntity.User.Username,
                Email = refreshTokenEntity.User.Email,
                FirstName = refreshTokenEntity.User.FirstName,
                LastName = refreshTokenEntity.User.LastName,
                Phone = refreshTokenEntity.User.Phone,
                Active = refreshTokenEntity.User.Active,
                EmailVerified = refreshTokenEntity.User.EmailVerified,
                Roles = roles,
                Permissions = permissions
            }
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(string userId)
    {
        var user = await context.Users.FindAsync(new object[] { userId });

        if (user == null)
        {
            return null;
        }

        var permissions = await permissionService.GetUserPermissionsAsync(user.Id);
        var roles = await permissionService.GetUserRolesAsync(user.Id);

        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Phone = user.Phone,
            Active = user.Active,
            EmailVerified = user.EmailVerified,
            Roles = roles,
            Permissions = permissions
        };
    }

    public async Task<List<string>> GetUserPermissionsAsync(string userId)
    {
        return await permissionService.GetUserPermissionsAsync(userId);
    }

    public async Task<List<string>> GetUserRolesAsync(string userId)
    {
        return await permissionService.GetUserRolesAsync(userId);
    }

    public async Task<bool> CheckPermissionAsync(string userId, string resource, string action)
    {
        return await permissionService.HasPermissionAsync(userId, resource, action);
    }

    public async Task ChangePasswordAsync(string userId, string currentPassword, string newPassword, string confirmNewPassword)
    {
        var user = await context.Users.FindAsync(new object[] { userId });

        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (!passwordHasher.VerifyPassword(currentPassword, user.PasswordHash))
        {
            throw new InvalidOperationException("Current password is incorrect");
        }

        if (newPassword != confirmNewPassword)
        {
            throw new ArgumentException("New passwords do not match");
        }

        if (newPassword.Length < 8)
        {
            throw new ArgumentException("New password must be at least 8 characters long");
        }

        user.PasswordHash = passwordHasher.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        await auditService.LogActivityAsync(
            user.Id,
            user.Username,
            "User.ChangePassword",
            "User",
            user.Id,
            "UPDATE",
            null,
            new { action = "password_changed" }
        );
    }

    public async Task AdminChangePasswordAsync(string userId, string newPassword, string confirmNewPassword)
    {
        var user = await context.Users.FindAsync(userId);

        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (newPassword != confirmNewPassword)
        {
            throw new ArgumentException("New passwords do not match");
        }

        if (newPassword.Length < 8)
        {
            throw new ArgumentException("New password must be at least 8 characters long");
        }

        user.PasswordHash = passwordHasher.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        await auditService.LogActivityAsync(
            user.Id,
            user.Username,
            "User.ChangePassword",
            "User",
            user.Id,
            "UPDATE",
            null,
            new { action = "password_changed" }
        );
    }

    public async Task<UserDto> UpdateUserProfileAsync(string userId, string email, string? firstName, string? lastName, string? phone, string? ipAddress,string? role,string? username,List<string> productionLines,string? userAgent)
    {
        var user = await context.Users.Include(v => v.UserRoles).Include(v => v.UserProductionLines).FirstOrDefaultAsync(v => v.Id == userId);

        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (email != user.Email)
        {
            var emailExists = await context.Users.AnyAsync(u => u.Email == email && u.Id != userId && u.Active);
            if (emailExists)
            {
                throw new InvalidOperationException("Email is already taken");
            }
        }
        if (await context.Users.AnyAsync(u => u.Username == username && u.Id != userId && u.Active))
            throw new InvalidOperationException("Username already exists");

        var oldValues = new { firstName = user.FirstName, lastName = user.LastName, phone = user.Phone, email = user.Email };

        context.UserRoles.RemoveRange(user.UserRoles);
        context.UserProductionLines.RemoveRange(user.UserProductionLines);

        user.UserProductionLines = productionLines.Select(v => new UserProductionLine
        {
            ProductionLineId = v,
            Active = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedBy = userAgent,
            UpdatedBy = userAgent
        }).ToList();

        if (role != null)
        {
            user.UserRoles = new List<UserRole>
            {
                new()
                {
                    RoleId = role,
                    AssignedAt = DateTime.UtcNow
                }
            };
        }

        
        if (!string.IsNullOrEmpty(username))
        {
            user.Username = username;
        }
        user.FirstName = firstName;
        user.LastName = lastName;
        user.Phone = phone;
        user.Email = email;
        user.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        await auditService.LogActivityAsync(
            user.Id,
            user.Username,
            "User.UpdateProfile",
            "User",
            user.Id,
            "UPDATE",
            oldValues,
            new { firstName = user.FirstName, lastName = user.LastName, phone = user.Phone, email = user.Email },
            ipAddress
        );

        var permissions = await permissionService.GetUserPermissionsAsync(user.Id);
        var roles = await permissionService.GetUserRolesAsync(user.Id);

        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Phone = user.Phone,
            Active = user.Active,
            EmailVerified = user.EmailVerified,
            Roles = roles,
            Permissions = permissions
        };
    }

    public async Task<string> UpdateUserThemeAsync(string userId, string themePreference, string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(themePreference))
        {
            throw new ArgumentException("Theme preference is required");
        }

        var validThemes = new[] { "gojo", "natural", "earth", "ocean" };
        if (!validThemes.Contains(themePreference.ToLower()))
        {
            throw new ArgumentException($"Invalid theme preference. Valid values: {string.Join(", ", validThemes)}");
        }

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        var oldTheme = user.ThemePreference;
        user.ThemePreference = themePreference.ToLower();
        user.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        await auditService.LogActivityAsync(
            user.Id,
            user.Username,
            "UpdateTheme",
            "User",
            user.Id,
            "UPDATE",
            oldTheme,
            user.ThemePreference,
            ipAddress
        );

        return user.ThemePreference;
    }

    public async Task ForgotPasswordAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            // Don't throw, just return to prevent enumeration
            return;
        }

        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !user.Active)
        {
            // Log for security monitoring but don't reveal user status
            await auditService.LogActivityAsync(null, email, "User.ForgotPassword", "User", null, "ATTEMPT", null, new { email, reason = user == null ? "User not found" : "User inactive" });
            return;
        }

        var resetToken = Guid.NewGuid().ToString("N");
        var resetTokenExpiry = DateTime.UtcNow.AddHours(24);

        user.PasswordResetToken = resetToken;
        user.PasswordResetExpiresAt = resetTokenExpiry;
        user.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        await auditService.LogActivityAsync(user.Id, user.Username, "User.ForgotPassword", "User", user.Id, "UPDATE", null, new { email = user.Email, tokenExpiry = resetTokenExpiry });

        // TODO: Send email with reset link
    }

    public async Task ResetPasswordAsync(string token, string newPassword, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new ArgumentException("Reset token is required");
        if (string.IsNullOrWhiteSpace(newPassword))
            throw new ArgumentException("New password is required");
        if (newPassword != confirmPassword)
            throw new ArgumentException("Passwords do not match");
        if (newPassword.Length < 8)
            throw new ArgumentException("Password must be at least 8 characters long");

        var user = await context.Users.FirstOrDefaultAsync(u => u.PasswordResetToken == token);

        if (user == null)
        {
            throw new InvalidOperationException("Invalid or expired reset token");
        }

        if (!user.PasswordResetExpiresAt.HasValue || user.PasswordResetExpiresAt.Value < DateTime.UtcNow)
        {
            await auditService.LogActivityAsync(user.Id, user.Username, "User.ResetPassword", "User", user.Id, "ATTEMPT", null, new { reason = "Token expired" });
            throw new InvalidOperationException("Reset token has expired");
        }

        if (!user.Active)
        {
            await auditService.LogActivityAsync(user.Id, user.Username, "User.ResetPassword", "User", user.Id, "ATTEMPT", null, new { reason = "User inactive" });
            throw new InvalidOperationException("User account is inactive");
        }

        var newPasswordHash = passwordHasher.HashPassword(newPassword);

        user.PasswordHash = newPasswordHash;
        user.PasswordResetToken = null;
        user.PasswordResetExpiresAt = null;
        user.UpdatedAt = DateTime.UtcNow;
        user.FailedLoginAttempts = 0;
        user.LockedUntil = null;

        var activeSessions = await context.LoginSessions.Where(s => s.UserId == user.Id && s.Active == true).ToListAsync();
        foreach (var session in activeSessions)
        {
            session.Active = false;
            session.LastActivityAt = DateTime.UtcNow;
        }

        var activeTokens = await context.RefreshTokens.Where(rt => rt.UserId == user.Id && rt.RevokedAt == null && rt.ExpiresAt > DateTime.UtcNow).ToListAsync();
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync();

        await auditService.LogActivityAsync(user.Id, user.Username, "User.ResetPassword", "User", user.Id, "UPDATE", null, new { email = user.Email, sessionsRevoked = activeSessions.Count, tokensRevoked = activeTokens.Count });
    }

    public async Task<List<LoginSessionDto>> GetLoginSessionsAsync(string userId)
    {
        return await context.LoginSessions
            .Where(s => s.UserId == userId && s.Active)
            .OrderByDescending(s => s.LastActivityAt)
            .Select(s => new LoginSessionDto
            {
                Id = s.Id,
                SessionToken = s.SessionToken,
                IpAddress = s.IpAddress,
                UserAgent = s.UserAgent,
                DeviceInfo = s.DeviceInfo,
                StartedAt = s.StartedAt,
                LastActivityAt = s.LastActivityAt,
                ExpiresAt = s.ExpiresAt,
                Active = s.Active
            })
            .ToListAsync();
    }
}