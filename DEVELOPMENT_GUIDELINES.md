# Development Guidelines - ProcureFresh

> ข้อกำหนดและแนวปฏิบัติในการพัฒนาระบบ ProcureFresh
>
> เอกสารนี้รวบรวม lessons learned และ best practices จากการพัฒนาจริง

---

## Table of Contents

1. [Authentication & Security](#1-authentication--security)
2. [Frontend Development Standards](#2-frontend-development-standards)
3. [Backend Development Standards](#3-backend-development-standards)
4. [Database Design Standards](#4-database-design-standards)
5. [User Interface Patterns](#5-user-interface-patterns)
6. [Data Flow Requirements](#6-data-flow-requirements)
7. [Error Handling](#7-error-handling)
8. [Code Quality Standards](#8-code-quality-standards)
9. [Testing Considerations](#9-testing-considerations)
10. [Performance Considerations](#10-performance-considerations)
11. [Security Best Practices](#11-security-best-practices)
12. [Maintenance Standards](#12-maintenance-standards)

---

## 1. 🔐 Authentication & Security

### 1.1 Session & Token Management

#### ✅ **CRITICAL: Logout Must Include Refresh Token**

**Problem Identified:**
- Frontend was only sending `userId` during logout
- Backend couldn't find and revoke the session
- No logout data was being recorded

**Solution:**
```typescript
// Frontend: AuthContext.tsx
const logout = async () => {
  if (user && refreshToken) {
    await authApi.logout(user.id, refreshToken);  // ✅ Include refreshToken
  }
};

// API: auth-api.ts
interface LogoutRequest {
  userId: string;
  refreshToken: string;  // ✅ Required, not optional
}
```

**Backend Requirements:**
```csharp
// LogoutCommandHandler.cs
public async Task<LogoutCommandResult> HandleAsync(LogoutCommand command)
{
    // 1. Hash and find refresh token
    var refreshTokenHash = _tokenHasher.HashToken(command.RefreshToken);
    var refreshToken = await _context.RefreshTokens
        .FirstOrDefaultAsync(rt => rt.Token == refreshTokenHash);

    // 2. Deactivate session
    session.Active = false;
    session.LastActivityAt = DateTime.UtcNow;

    // 3. Update login_history
    loginHistory.LogoutAt = DateTime.UtcNow;

    // 4. Revoke refresh token
    refreshToken.RevokedAt = DateTime.UtcNow;
    refreshToken.RevokedByIp = command.IpAddress;

    // 5. Log audit trail
    await _auditService.LogLogoutAsync(userId, sessionToken, ipAddress);

    await _context.SaveChangesAsync();
}
```

#### ✅ **Complete Logout Recording Checklist**

- [ ] Set `session.Active = false`
- [ ] Update `session.LastActivityAt`
- [ ] Set `loginHistory.LogoutAt`
- [ ] Set `refreshToken.RevokedAt`
- [ ] Set `refreshToken.RevokedByIp`
- [ ] Call `LogLogoutAsync` for audit trail
- [ ] Save changes to database

---

### 1.2 Password Security

#### ✅ **MUST: Show/Hide Password Toggle**

**Implementation Pattern:**
```typescript
// State
const [showPassword, setShowPassword] = useState(false);

// UI Structure
<div className="relative">
  <input
    type={showPassword ? 'text' : 'password'}
    className="w-full pr-12"  // Space for button
  />
  <button
    type="button"  // Prevent form submission
    onClick={() => setShowPassword(!showPassword)}
    className="absolute right-3 top-1/2 -translate-y-1/2"
  >
    {showPassword ? <EyeSlashIcon /> : <EyeIcon />}
  </button>
</div>
```

**Icons:**
- 👁️ Eye Icon = Password is hidden (click to show)
- 👁️‍🗨️ Eye Slash Icon = Password is visible (click to hide)

#### ✅ **Password Validation Requirements**

```typescript
// Client-side validation
if (newPassword.length < 8) {
  return 'Password must be at least 8 characters';
}

if (newPassword !== confirmPassword) {
  return 'Passwords do not match';
}

// Server-side validation (C#)
if (command.NewPassword.Length < 8) {
    return new ChangePasswordCommandResult {
        Success = false,
        Message = "New password must be at least 8 characters long"
    };
}
```

---

### 1.3 JWT & Token Management

#### ✅ **Auto-load Theme on Login**

```typescript
// AuthContext.tsx - Login function
const response = await authApi.login(loginKey, password);

if (response.success) {
  setUser(response.user);

  // Auto-load theme from user preference
  if (response.user.themePreference) {
    changeTheme(response.user.themePreference as AppTheme);
  }
}

// Also on mount (restore from localStorage)
useEffect(() => {
  const savedUser = localStorage.getItem(USER_KEY);
  if (savedUser) {
    const parsedUser = JSON.parse(savedUser);
    if (parsedUser.themePreference) {
      changeTheme(parsedUser.themePreference);
    }
  }
}, [changeTheme]);
```

---

## 2. 🎨 Frontend Development Standards

### 2.1 Component Structure

#### ✅ **Reusable Layout Components**

```typescript
// AppLayout - Consistent header/navigation across all pages
export default function HomePage() {
  return (
    <ProtectedRoute>
      <AppLayout>
        <HomeContent />
      </AppLayout>
    </ProtectedRoute>
  );
}
```

**Key Components:**
- `AppLayout` - Header, navigation, user menu
- `ProtectedRoute` - Authentication guard
- `UserProfileMenu` - User actions dropdown

---

### 2.2 Form Design Standards

#### ✅ **Input Field Requirements**

```typescript
<div>
  <label className="block text-sm font-medium text-gray-700 mb-2">
    Field Label  {/* Clear label */}
  </label>
  <input
    type="text"
    required  {/* HTML5 validation */}
    className="w-full px-4 py-3 border rounded-lg focus:ring-2"
    placeholder="Helpful placeholder text"
  />
  {error && (
    <p className="mt-1 text-sm text-red-600">{error}</p>
  )}
</div>
```

**Requirements:**
- ✅ Descriptive labels
- ✅ Placeholder text
- ✅ Validation feedback
- ✅ Error messages
- ✅ Loading states
- ✅ Focus states

---

### 2.3 User Experience Patterns

#### ✅ **Optimistic UI Updates**

```typescript
const handleThemeChange = async (theme: AppTheme) => {
  // 1. Update UI immediately (optimistic)
  changeTheme(theme);

  try {
    // 2. Sync with backend
    await authApi.updateTheme(userId, theme, accessToken);
  } catch (error) {
    // 3. Don't revert - theme is already changed
    console.error('Failed to save theme:', error);
  }
};
```

#### ✅ **Loading States**

```typescript
const [loading, setLoading] = useState(false);

<button disabled={loading}>
  {loading ? 'Saving...' : 'Save Changes'}
</button>
```

#### ✅ **Success/Error Messages**

```typescript
const [message, setMessage] = useState<{
  type: 'success' | 'error';
  text: string;
} | null>(null);

{message && (
  <div className={
    message.type === 'success'
      ? 'bg-green-50 text-green-800 border-green-200'
      : 'bg-red-50 text-red-800 border-red-200'
  }>
    {message.text}
  </div>
)}
```

---

### 2.4 Theme System Implementation

#### ✅ **Dynamic Theming Pattern**

```typescript
// 1. Theme configuration
const themes = {
  gojo: {
    colors: {
      primary: '#E91E8C',
      gradientStart: '#E91E8C',
      gradientEnd: '#FF6B9D',
      // ...
    }
  },
  // ... other themes
};

// 2. Apply theme dynamically
<div
  style={{
    background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
  }}
>
```

**Theme Persistence:**
- localStorage (immediate reload)
- Database (persistent across devices)

---

## 3. 🔧 Backend Development Standards

### 3.1 CQRS Pattern

#### ✅ **Commands vs Queries**

```csharp
// COMMAND - Write operation
public class UpdateUserProfileCommand
{
    public string UserId { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? IpAddress { get; set; }
}

public class UpdateUserProfileCommandHandler
{
    public async Task<UpdateUserProfileCommandResult> HandleAsync(
        UpdateUserProfileCommand command)
    {
        // 1. Validate
        // 2. Update
        // 3. Save
        // 4. Audit log
    }
}

// QUERY - Read operation
public class GetUserByIdQuery
{
    public string UserId { get; set; } = null!;
}

public class GetUserByIdQueryHandler
{
    public async Task<GetUserByIdQueryResult> HandleAsync(
        GetUserByIdQuery query)
    {
        // 1. Fetch
        // 2. Map to DTO
        // 3. Return
    }
}
```

---

### 3.2 Command/Handler Pattern

#### ✅ **Standard Command Structure**

```csharp
/// <summary>
/// Command สำหรับการอัปเดตข้อมูลโปรไฟล์ผู้ใช้
/// </summary>
public class UpdateUserProfileCommand
{
    // Required business fields
    public string UserId { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    // Audit field - populated by API endpoint
    public string? IpAddress { get; set; }
}

/// <summary>
/// Response สำหรับ UpdateUserProfileCommand
/// </summary>
public class UpdateUserProfileCommandResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public UserProfileDto? User { get; set; }
}
```

---

### 3.3 Handler Responsibilities

#### ✅ **Complete Handler Implementation**

```csharp
public class UpdateUserProfileCommandHandler
{
    private readonly IAuthDbContext _context;
    private readonly IAuditService _auditService;

    public async Task<UpdateUserProfileCommandResult> HandleAsync(
        UpdateUserProfileCommand command)
    {
        // 1. VALIDATE - User exists
        var user = await _context.Users.FindAsync(command.UserId);
        if (user == null) {
            return new UpdateUserProfileCommandResult {
                Success = false,
                Message = "User not found"
            };
        }

        // 2. VALIDATE - Business rules (email uniqueness)
        if (command.Email != user.Email) {
            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == command.Email && u.Id != command.UserId);

            if (emailExists) {
                return new UpdateUserProfileCommandResult {
                    Success = false,
                    Message = "Email is already taken"
                };
            }
        }

        // 3. CAPTURE OLD VALUES - For audit
        var oldValues = new {
            firstName = user.FirstName,
            email = user.Email
        };

        // 4. UPDATE ENTITY
        user.FirstName = command.FirstName;
        user.Email = command.Email;
        user.UpdatedAt = DateTime.UtcNow;

        // 5. SAVE CHANGES
        await _context.SaveChangesAsync();

        // 6. AUDIT LOG
        await _auditService.LogActivityAsync(
            user.Id,
            user.Username,
            "User.UpdateProfile",
            "User",
            user.Id,
            "UPDATE",
            oldValues,
            new { firstName = user.FirstName, email = user.Email },
            command.IpAddress,
            null
        );

        // 7. RETURN SUCCESS
        return new UpdateUserProfileCommandResult {
            Success = true,
            Message = "Profile updated successfully",
            User = MapToDto(user)
        };
    }
}
```

**Handler Checklist:**
- [ ] Validate entity existence
- [ ] Validate business rules
- [ ] Capture old values for audit
- [ ] Update entity
- [ ] Save changes
- [ ] Log audit trail
- [ ] Return appropriate result

---

### 3.4 API Endpoint Pattern

#### ✅ **Minimal API Pattern**

```csharp
auth.MapPatch("/users/{userId}/profile", async (
    HttpContext httpContext,
    string userId,
    [FromBody] UpdateUserProfileCommand command,
    [FromServices] UpdateUserProfileCommandHandler handler) =>
{
    // 1. Set userId from route parameter
    command.UserId = userId;

    // 2. Populate audit fields from HTTP context
    var (ipAddress, _, _) = httpContext.GetClientInfo();
    command.IpAddress = ipAddress;

    // 3. Execute handler
    var result = await handler.HandleAsync(command);

    // 4. Return appropriate HTTP response
    if (!result.Success) {
        return Results.BadRequest(result);
    }

    return Results.Ok(result);
})
.WithName("UpdateUserProfile")
.WithSummary("Update user profile")
.WithDescription("Update user profile information (name, phone, email)");
```

---

## 4. 🗄️ Database Design Standards

### 4.1 Session Management Tables

```sql
-- Active sessions
CREATE TABLE login_sessions (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) NOT NULL,
    session_token VARCHAR(512) NOT NULL,
    refresh_token_id VARCHAR(64),
    active BOOLEAN DEFAULT TRUE,
    last_activity_at TIMESTAMPTZ,
    -- ... other fields
);

-- Historical records
CREATE TABLE login_history (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) NOT NULL,
    session_token VARCHAR(512),
    login_at TIMESTAMPTZ NOT NULL,
    logout_at TIMESTAMPTZ,  -- ✅ Set on logout
    -- ... other fields
);

-- Token management
CREATE TABLE refresh_tokens (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) NOT NULL,
    token VARCHAR(512) NOT NULL,  -- SHA256 hashed
    revoked_at TIMESTAMPTZ,       -- ✅ Set on logout/revoke
    revoked_by_ip VARCHAR(45),    -- ✅ Track who revoked
    -- ... other fields
);
```

---

### 4.2 Audit Trail Requirements

#### ✅ **Comprehensive Logging**

All sensitive operations must be logged:

```csharp
// Profile changes
await _auditService.LogActivityAsync(
    userId, username, "User.UpdateProfile",
    "User", userId, "UPDATE",
    oldValues, newValues, ipAddress, null
);

// Password changes
await _auditService.LogActivityAsync(
    userId, username, "User.ChangePassword",
    "User", userId, "UPDATE",
    null, new { action = "password_changed" },
    null, null
);

// Theme changes
await _auditService.LogActivityAsync(
    userId, username, "UpdateTheme",
    "User", userId, "UPDATE",
    oldTheme, newTheme, ipAddress, null
);

// Logout
await _auditService.LogLogoutAsync(userId, sessionToken, ipAddress);
```

---

## 5. 📱 User Interface Patterns

### 5.1 Profile Management - Tab Pattern

```typescript
type TabType = 'profile' | 'password' | 'theme';

const tabs = [
  { id: 'profile', label: 'Profile Information', icon: '...' },
  { id: 'password', label: 'Change Password', icon: '...' },
  { id: 'theme', label: 'Theme Settings', icon: '...' },
];

const [activeTab, setActiveTab] = useState<TabType>('profile');

// Tab navigation
{tabs.map((tab) => (
  <button
    onClick={() => setActiveTab(tab.id)}
    className={activeTab === tab.id ? 'active' : ''}
    style={{
      borderColor: activeTab === tab.id ? themeConfig.colors.primary : 'transparent',
    }}
  >
    {tab.label}
  </button>
))}

// Tab content
{activeTab === 'profile' && <ProfileForm />}
{activeTab === 'password' && <PasswordForm />}
{activeTab === 'theme' && <ThemeSelector />}
```

---

### 5.2 Form Validation Pattern

```typescript
const handleSubmit = async (e: React.FormEvent) => {
  e.preventDefault();
  setLoading(true);
  setMessage(null);

  // Client-side validation
  if (newPassword !== confirmPassword) {
    setMessage({ type: 'error', text: 'Passwords do not match' });
    setLoading(false);
    return;
  }

  if (newPassword.length < 8) {
    setMessage({ type: 'error', text: 'Password must be at least 8 characters' });
    setLoading(false);
    return;
  }

  try {
    // API call
    const response = await authApi.changePassword(
      userId, currentPassword, newPassword, confirmPassword, accessToken
    );

    if (response.success) {
      setMessage({ type: 'success', text: response.message });
      // Clear form
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
    } else {
      setMessage({ type: 'error', text: response.message });
    }
  } catch (error) {
    setMessage({ type: 'error', text: 'Failed to change password' });
  } finally {
    setLoading(false);
  }
};
```

---

### 5.3 Visual Hierarchy - User Info Card

```typescript
<div
  className="p-6 rounded-xl text-white"
  style={{
    background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
  }}
>
  <div className="flex items-center gap-4">
    {/* Avatar with initials */}
    <div className="w-20 h-20 rounded-full bg-white/20 flex items-center justify-center text-2xl font-bold">
      {user?.firstName?.charAt(0)}
      {user?.lastName?.charAt(0)}
    </div>

    {/* User info */}
    <div>
      <h2 className="text-2xl font-bold">
        {user?.firstName} {user?.lastName}
      </h2>
      <p className="text-white/90">{user?.email}</p>

      {/* Roles badges */}
      {user?.roles && (
        <div className="flex gap-2 mt-2">
          {user.roles.map((role) => (
            <span className="px-3 py-1 bg-white/20 rounded-full text-sm">
              {role.name}
            </span>
          ))}
        </div>
      )}
    </div>
  </div>
</div>
```

---

## 6. 🔄 Data Flow Requirements

### 6.1 Frontend → Backend

#### ✅ **Required Data Checklist**

```typescript
// Logout - MUST include refreshToken
await authApi.logout(userId, refreshToken);  // ✅

// Profile Update - Include all changed fields
await authApi.updateProfile(userId, {
  firstName: firstName || null,
  lastName: lastName || null,
  phone: phone || null,
  email: email,  // Required
}, accessToken);

// Password Change - Include all password fields
await authApi.changePassword(
  userId,
  currentPassword,
  newPassword,
  confirmPassword,  // For double-check
  accessToken
);
```

---

### 6.2 Backend → Frontend

#### ✅ **Consistent Response Format**

```typescript
interface ApiResponse<T = any> {
  success: boolean;
  message: string;
  data?: T;  // Optional payload
}

// Login response
interface LoginResponse extends ApiResponse {
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
  user: User;
}

// Update response
interface UpdateResponse extends ApiResponse {
  user?: UserProfileDto;
}
```

---

## 7. ⚠️ Error Handling

### 7.1 Frontend Error Pattern

```typescript
try {
  const response = await apiCall();

  if (response.success) {
    setMessage({ type: 'success', text: response.message });
    // Handle success
  } else {
    setMessage({ type: 'error', text: response.message });
  }
} catch (error) {
  console.error('Operation error:', error);
  setMessage({
    type: 'error',
    text: error instanceof Error ? error.message : 'Operation failed'
  });
} finally {
  setIsLoading(false);
}
```

---

### 7.2 Backend Error Pattern

```csharp
public async Task<CommandResult> HandleAsync(Command command)
{
    // Validation errors - return structured response
    if (user == null) {
        return new CommandResult {
            Success = false,
            Message = "User not found"
        };
    }

    if (emailExists) {
        return new CommandResult {
            Success = false,
            Message = "Email is already taken"
        };
    }

    // Success case
    return new CommandResult {
        Success = true,
        Message = "Operation completed successfully",
        Data = result
    };
}
```

---

## 8. 🎯 Code Quality Standards

### 8.1 Type Safety

#### TypeScript
```typescript
// ✅ Good - Explicit interfaces
interface LogoutRequest {
  userId: string;
  refreshToken: string;
}

// ❌ Bad - Using any
const response: any = await apiCall();
```

#### C# Null Safety
```csharp
// ✅ Good - Explicit null handling
public string UserId { get; set; } = null!;  // Required, DB provides
public string? FirstName { get; set; }       // Optional

// ❌ Bad - Ambiguous nullability
public string FirstName { get; set; }
```

---

### 8.2 Naming Conventions

```csharp
// Commands
UpdateUserProfileCommand
ChangePasswordCommand
LogoutCommand

// Handlers
UpdateUserProfileCommandHandler
ChangePasswordCommandHandler
LogoutCommandHandler

// Results
UpdateUserProfileCommandResult
ChangePasswordCommandResult
LogoutCommandResult

// Services
IAuditService
IPasswordHasher
IJwtService
```

```typescript
// API functions
authApi.updateProfile()
authApi.changePassword()
authApi.logout()

// Components
UserProfileMenu
AppLayout
ProtectedRoute
```

---

### 8.3 Documentation

#### XML Comments (Backend)
```csharp
/// <summary>
/// Command สำหรับการอัปเดตข้อมูลโปรไฟล์ผู้ใช้
/// </summary>
public class UpdateUserProfileCommand
{
    /// <summary>
    /// ID ของผู้ใช้
    /// </summary>
    public string UserId { get; set; } = null!;
}
```

#### JSDoc Comments (Frontend)
```typescript
/**
 * Update user profile information
 * @param userId - User ID
 * @param data - Profile data to update
 * @param accessToken - JWT access token
 */
updateProfile: async (userId: string, data: ProfileData, accessToken?: string)
```

---

## 9. 🔍 Testing Considerations

### 9.1 Manual Testing Checklist

#### Profile Update
- [ ] Can update firstName
- [ ] Can update lastName
- [ ] Can update phone
- [ ] Can update email
- [ ] Email uniqueness validation works
- [ ] Changes saved to database
- [ ] Audit log created
- [ ] Success message displays

#### Password Change
- [ ] Current password validation
- [ ] New password length validation (min 8)
- [ ] Password match validation
- [ ] Password changed in database (hashed)
- [ ] Audit log created
- [ ] Success message displays
- [ ] Form clears on success

#### Theme Change
- [ ] Theme changes immediately (optimistic)
- [ ] Theme saved to database
- [ ] Theme persists after logout/login
- [ ] Theme syncs across tabs
- [ ] All 4 themes work correctly

#### Logout
- [ ] Session deactivated
- [ ] Logout timestamp recorded
- [ ] Refresh token revoked
- [ ] Audit log created
- [ ] Redirects to login page
- [ ] localStorage cleared

---

### 9.2 Validation Testing

```typescript
// Test Cases
describe('Password Validation', () => {
  test('Rejects password < 8 characters', () => {
    expect(validatePassword('short')).toBe(false);
  });

  test('Accepts password >= 8 characters', () => {
    expect(validatePassword('longenough')).toBe(true);
  });

  test('Passwords must match', () => {
    expect(passwordsMatch('pass123', 'pass456')).toBe(false);
    expect(passwordsMatch('pass123', 'pass123')).toBe(true);
  });
});
```

---

## 10. 📊 Performance Considerations

### 10.1 Optimistic Updates

```typescript
// ✅ Good - Immediate UI feedback
const handleThemeChange = async (theme: AppTheme) => {
  changeTheme(theme);  // Update UI immediately

  try {
    await authApi.updateTheme(userId, theme);  // Sync to backend
  } catch (error) {
    // Don't revert - already changed
    console.error('Failed to save theme:', error);
  }
};

// ❌ Bad - Wait for server response
const handleThemeChange = async (theme: AppTheme) => {
  setLoading(true);
  await authApi.updateTheme(userId, theme);
  changeTheme(theme);  // Only change after server confirms
  setLoading(false);
};
```

---

### 10.2 Caching Strategy

```typescript
// Theme - localStorage + database
// Load from localStorage immediately on mount
useEffect(() => {
  const savedTheme = localStorage.getItem('theme');
  if (savedTheme) {
    changeTheme(savedTheme);
  }
}, []);

// Sync with database on login
const login = async (loginKey: string, password: string) => {
  const response = await authApi.login(loginKey, password);

  // Database theme overrides localStorage
  if (response.user.themePreference) {
    changeTheme(response.user.themePreference);
    localStorage.setItem('theme', response.user.themePreference);
  }
};
```

---

## 11. 🔐 Security Best Practices

### 11.1 Server-Side Validation

```csharp
// ✅ Always validate on server
public async Task<Result> HandleAsync(Command command)
{
    // Never trust client data
    if (string.IsNullOrWhiteSpace(command.Email)) {
        return Error("Email is required");
    }

    if (!IsValidEmail(command.Email)) {
        return Error("Invalid email format");
    }

    // Business rules
    if (await EmailExists(command.Email)) {
        return Error("Email already taken");
    }
}

// ❌ Don't rely only on frontend validation
```

---

### 11.2 Sensitive Data Handling

```csharp
// ✅ Good - Hash passwords
user.PasswordHash = _passwordHasher.HashPassword(password);

// ✅ Good - Hash tokens before storage
var tokenHash = _tokenHasher.HashToken(refreshToken);
refreshToken.Token = tokenHash;

// ❌ Never log passwords
_logger.LogInformation("User {UserId} changed password", userId);  // ✅
_logger.LogInformation("Password: {Password}", password);          // ❌ NEVER!
```

---

### 11.3 IP Address Tracking

```csharp
// Track IP for all sensitive operations
var (ipAddress, userAgent, deviceInfo) = httpContext.GetClientInfo();

command.IpAddress = ipAddress;  // For audit trail

// Store in:
// - refresh_tokens.revoked_by_ip
// - login_history.ip_address
// - audit_logs (via IAuditService)
```

---

## 12. 📝 Maintenance Standards

### 12.1 Dependency Injection

```csharp
// Program.cs - MUST register all handlers
builder.Services.AddScoped<UpdateUserProfileCommandHandler>();
builder.Services.AddScoped<ChangePasswordCommandHandler>();
builder.Services.AddScoped<UpdateUserThemeCommandHandler>();

// ❌ Forgetting to register causes runtime errors
```

---

### 12.2 File Organization

```
Backend:
├── PCF.Application/
│   ├── Auth/
│   │   ├── Commands/
│   │   │   ├── UpdateUserProfileCommand.cs
│   │   │   ├── ChangePasswordCommand.cs
│   │   │   └── UpdateUserThemeCommand.cs
│   │   ├── Handlers/
│   │   │   ├── UpdateUserProfileCommandHandler.cs
│   │   │   ├── ChangePasswordCommandHandler.cs
│   │   │   └── UpdateUserThemeCommandHandler.cs
│   │   └── DTOs/
│   │       └── AuthResponseDto.cs

Frontend:
├── src/
│   ├── app/
│   │   ├── login/page.tsx
│   │   ├── profile/page.tsx
│   │   └── page.tsx
│   ├── components/
│   │   ├── AppLayout.tsx
│   │   ├── UserProfileMenu.tsx
│   │   └── ProtectedRoute.tsx
│   ├── contexts/
│   │   ├── AuthContext.tsx
│   │   └── ThemeContext.tsx
│   └── lib/
│       ├── auth-api.ts
│       └── api-client.ts
```

---

## 🔴 Critical Requirements Summary

### Must Do (CRITICAL)

1. **Logout MUST send refresh token**
   - Without it, no logout data is recorded
   - Session cannot be properly closed

2. **Password input MUST have show/hide toggle**
   - Improves user experience
   - Reduces login errors

3. **All sensitive operations MUST log audit trail**
   - Profile changes
   - Password changes
   - Theme changes
   - Login/Logout

### Should Do (IMPORTANT)

4. **Validate on both frontend and backend**
   - Frontend for UX
   - Backend for security

5. **Use optimistic updates for better UX**
   - Update UI immediately
   - Sync with backend asynchronously

6. **Consistent error handling**
   - Try-catch-finally pattern
   - User-friendly messages

### Nice to Have

7. **Loading states for all async operations**
8. **Success feedback for all actions**
9. **Responsive design for all screens**

---

## 📚 References

- **CLAUDE.md** - Project overview and architecture
- **technical.md** - Detailed technical specifications
- **TROUBLESHOOTING_FK_CONSTRAINT.md** - Database patterns

---

**Last Updated:** 2025-10-22
**Version:** 1.0
**Author:** Development Team
