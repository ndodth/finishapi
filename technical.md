# Technical Examples & Flow Documentation

This document contains detailed technical examples, code patterns, and workflow diagrams for the ProcureFresh system. These examples supplement the main CLAUDE.md documentation.

## Table of Contents
1. [Business Flow Process](#business-flow-process)
2. [Authentication & Authorization](#authentication--authorization)
3. [Recommended Backend Structure](#recommended-backend-structure)
4. [Recommended Frontend Structure](#recommended-frontend-structure)
5. [Database Insert Patterns](#database-insert-patterns)
6. [PostgreSQL-Specific Features](#postgresql-specific-features)
7. [Mobile Operation Mode Data Flows](#mobile-operation-mode-data-flows)
8. [Sync Queue System Flow](#sync-queue-system-flow)
9. [Sync Status Indicators](#sync-status-indicators)
10. [Mode Switching Flow](#mode-switching-flow)
11. [Responsive Design Code Patterns](#responsive-design-code-patterns)
12. [Theme Color Palettes](#theme-color-palettes)
13. [Backend Logging Examples](#backend-logging-examples)
14. [Migration Plan & Examples](#migration-plan--examples)

---

## Business Flow Process

### Overview
ProcureFresh manages the complete procurement cycle from customer orders to delivery, with automatic purchase requisition generation and multi-round delivery scheduling.

### Complete Business Flow

```
┌─────────────────────────────────────────────────────────────────────┐
│ 1. CUSTOMER ORDER RECEPTION                                         │
│    ลูกค้าส่งยอด (per วัน/รอบ) → สร้าง Customer Order (หัว/บรรทัด)    │
└─────────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────────┐
│ 2. AUTOMATIC DEMAND CALCULATION & PR GENERATION                     │
│    ระบบคำนวณยอดรวมที่ต้องใช้แต่ละสินค้า                              │
│    → เปรียบเทียบ สต็อกพร้อมใช้                                       │
│    → สร้าง Purchase Requisition (PR) อัตโนมัติถ้าขาด                │
└─────────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────────┐
│ 3. PURCHASE ORDER CREATION                                          │
│    แปลง PR → Purchase Order (PO) ไปยัง Supplier                     │
│    (กำหนดวันรับเข้า/รอบรับ)                                          │
└─────────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────────┐
│ 4. GOODS RECEIPT & INVENTORY MANAGEMENT                             │
│    รับสินค้า (GRN) เข้าคลังและล็อต                                  │
│    ต้นทุนตาม PO (FIFO/AVG ได้)                                      │
└─────────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────────┐
│ 5. DELIVERY DISTRIBUTION BY ROUNDS                                  │
│    จัดกระจายตามลูกค้า แยก รอบส่ง (รอบที่ 1, 2, 3)                   │
└─────────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────────┐
│ 6. REPORTING & EXPORT                                               │
│    ออกรายงานแบบไฟล์:                                                 │
│    - แถว = สินค้า                                                    │
│    - คอลัมน์ = ลูกค้าย่อ                                             │
│    - มียอดสั่ง, สต็อก, รวมต่อแถว                                    │
│    - รองรับหน่วยหลัก + ราคา/ต้นทุน                                  │
└─────────────────────────────────────────────────────────────────────┘
```

### Detailed Step Breakdown

#### Step 1: Customer Order Reception
**Input**: ยอดสั่งซื้อจากลูกค้า (รายวัน/รายรอบ)

**Process**:
- สร้าง Sales Order Header (หัว)
- สร้าง Sales Order Lines (บรรทัด) สำหรับแต่ละรายการสินค้า
- บันทึกข้อมูลลูกค้า, วันที่ส่ง, รอบส่ง

**Output**: Sales Order พร้อมสถานะ "Pending"

**Tables Involved**:
- `sales_order` (หัว)
- `sales_order_line` (บรรทัด)
- `customer` (ข้อมูลลูกค้า)

---

#### Step 2: Automatic Demand Calculation & PR Generation
**Input**: Sales Orders ทั้งหมดที่ยังไม่ได้จัดสรร

**Process**:
1. **รวมยอดความต้องการ**: คำนวณยอดรวมแต่ละสินค้าจาก Sales Order Lines ทั้งหมด
2. **เช็คสต็อกพร้อมใช้**: ดึงข้อมูล Available Stock จาก `stock_lot`
3. **คำนวณยอดขาด**: ยอดต้องการ - สต็อกพร้อมใช้ = ยอดขาด
4. **สร้าง PR อัตโนมัติ**: ถ้ายอดขาด > 0 → สร้าง Purchase Requisition

**Business Rules**:
- ระบบต้องพิจารณา Safety Stock (ถ้ามีการกำหนด)
- รองรับ Lead Time ของแต่ละ Supplier
- สามารถรวม PR หลายรายการเป็น 1 PO ได้

**Output**: Purchase Requisition Lines

**Tables Involved**:
- `sales_order_line` (ความต้องการ)
- `stock_lot` (สต็อกคงเหลือ)
- `purchase_requisition` (PR ที่สร้างใหม่)

---

#### Step 3: Purchase Order Creation
**Input**: Purchase Requisition (approved)

**Process**:
1. เลือก Supplier ตามสินค้าและเงื่อนไข
2. แปลง PR Lines → PO Lines
3. กำหนดวันที่รับสินค้า (Expected Receipt Date)
4. กำหนดรอบรับสินค้า (ถ้ามี)
5. ระบุราคาและเงื่อนไขการชำระเงิน

**Business Rules**:
- แต่ละสินค้าอาจมี Preferred Supplier
- สามารถรวมหลาย PR เป็น 1 PO ได้
- ต้องมีการ Approve PO ก่อนส่งให้ Supplier

**Output**: Purchase Order

**Tables Involved**:
- `purchase_requisition`
- `purchase_order` (หัว)
- `purchase_order_line` (บรรทัด)
- `supplier`

---

#### Step 4: Goods Receipt & Inventory Management
**Input**: Purchase Order + สินค้าที่รับจริง

**Process**:
1. สร้าง Goods Receipt Note (GRN)
2. บันทึกจำนวนที่รับจริง (อาจไม่ตรงกับ PO)
3. สร้าง Stock Lot พร้อมข้อมูล:
   - ต้นทุนตาม PO
   - วันที่รับ (สำหรับ FIFO)
   - Lot Number
4. อัปเดต Stock Move (IN)
5. อัปเดตสถานะ PO เป็น "Received" (เต็ม/บางส่วน)

**Costing Methods**:
- **FIFO**: First In, First Out (ตามวันที่รับ)
- **AVG**: Average Cost (ราคาเฉลี่ย)

**Output**: Stock Lot พร้อมใช้งาน

**Tables Involved**:
- `purchase_order_line`
- `stock_lot` (เพิ่มสต็อกใหม่)
- `stock_move` (IN)
- `warehouse`

---

#### Step 5: Delivery Distribution by Rounds
**Input**: Sales Orders + Available Stock

**Process**:
1. จัดสรรสินค้าตาม Sales Order Lines
2. แบ่งรอบส่ง (รอบที่ 1, 2, 3, ...) ตามกำหนดเวลา
3. สร้าง Delivery Orders แยกตามรอบ
4. จัดเตรียมใบส่งของ (Delivery Note)
5. อัปเดต Stock Move (OUT)
6. ตัด Stock Lot ตาม FIFO/AVG

**Business Rules**:
- แต่ละลูกค้าอาจมีรอบส่งต่างกัน
- ต้องตรวจสอบสต็อกพร้อมส่งก่อนสร้าง Delivery Order
- รองรับ Partial Delivery (ส่งไม่ครบ)

**Output**: Delivery Orders แยกตามรอบ

**Tables Involved**:
- `sales_order`
- `sales_order_line`
- `stock_lot` (ตัดสต็อก)
- `stock_move` (OUT)

---

#### Step 6: Reporting & Export
**Input**: ข้อมูลคำสั่งซื้อ, สต็อก, ต้นทุน

**Report Format**:
```
┌──────────────┬──────────┬──────────┬──────────┬─────────┐
│   Product    │ Customer │ Customer │ Customer │  Total  │
│     Name     │    A     │    B     │    C     │  Qty    │
├──────────────┼──────────┼──────────┼──────────┼─────────┤
│ Product 1    │   100    │   200    │   150    │   450   │
│ Product 2    │    50    │   100    │    75    │   225   │
│ Product 3    │   200    │   300    │   250    │   750   │
├──────────────┼──────────┼──────────┼──────────┼─────────┤
│ Available    │   350    │   600    │   475    │  1425   │
│ Stock        │   (OK)   │  (Low)   │   (OK)   │         │
└──────────────┴──────────┴──────────┴──────────┴─────────┘
```

**Report Features**:
- **แถว** = สินค้า (Product)
- **คอลัมน์** = ลูกค้าย่อ (Customer Abbreviation)
- **ข้อมูลในเซลล์**:
  - ยอดสั่งซื้อ (Order Quantity)
  - สต็อกพร้อมใช้ (Available Stock)
  - รวมยอดต่อแถว (Total per Product)
- **รองรับข้อมูลเพิ่มเติม**:
  - หน่วยหลัก (Base UOM)
  - ราคาต่อหน่วย (Unit Price)
  - ต้นทุนต่อหน่วย (Unit Cost)
  - มูลค่ารวม (Total Value)

**Export Formats**:
- Excel (.xlsx)
- CSV
- PDF

**Tables Involved**:
- `sales_order_line`
- `product`
- `customer`
- `stock_lot`
- `product_uom`

---

### Key Business Rules Summary

1. **Automatic PR Generation**:
   - เมื่อสต็อก < ยอดต้องการ → สร้าง PR อัตโนมัติ
   - พิจารณา Safety Stock และ Lead Time

2. **Multi-Round Delivery**:
   - รองรับการส่งหลายรอบต่อวัน
   - แต่ละลูกค้าสามารถมีรอบส่งต่างกัน

3. **Inventory Costing**:
   - รองรับ FIFO และ Average Cost
   - ต้นทุนอิงตาม PO

4. **Stock Allocation**:
   - จัดสรรแบบ FIFO (Stock Lot เก่าออกก่อน)
   - ตรวจสอบสต็อกพร้อมใช้ก่อนสร้าง Delivery Order

5. **Report Matrix**:
   - แนวนอน = ลูกค้า
   - แนวตั้ง = สินค้า
   - รวมยอดทั้งแถวและคอลัมน์

---

## Authentication & Authorization

### Overview

ProcureFresh implements a comprehensive JWT-based authentication and authorization system following industry best practices and CQRS pattern.

### Architecture

```
┌──────────────────────────────────────────────────────────────────┐
│                     CLIENT (Frontend/Mobile)                     │
│          Login Request (Username/Password)                       │
└──────────────────────────────────────────────────────────────────┘
                              ↓
┌──────────────────────────────────────────────────────────────────┐
│                    Auth Endpoints (/api/auth)                    │
│  POST /login, /register, /logout, /refresh, /change-password    │
└──────────────────────────────────────────────────────────────────┘
                              ↓
┌──────────────────────────────────────────────────────────────────┐
│                       CQRS Handlers                              │
│  Commands: Login, Register, Logout, RefreshToken, ChangePassword│
│  Queries: GetUser, GetPermissions, GetRoles, CheckPermission    │
└──────────────────────────────────────────────────────────────────┘
                              ↓
┌──────────────────────────────────────────────────────────────────┐
│                       Auth Services                              │
│  - JwtService (Token Generation/Validation)                      │
│  - PasswordHasher (BCrypt Hashing)                               │
│  - PermissionService (Permission Checking)                       │
│  - AuditService (Event Logging)                                  │
└──────────────────────────────────────────────────────────────────┘
                              ↓
┌──────────────────────────────────────────────────────────────────┐
│                    Database (PostgreSQL)                         │
│  users, roles, permissions, user_roles, role_permissions,        │
│  user_permissions, refresh_tokens, login_sessions, audit_logs    │
└──────────────────────────────────────────────────────────────────┘
```

### Database Schema

#### Authentication Tables

**users** - User accounts
```sql
CREATE TABLE users (
    id VARCHAR(64) PRIMARY KEY,
    username VARCHAR(64) UNIQUE NOT NULL,
    email VARCHAR(256) UNIQUE NOT NULL,
    password_hash VARCHAR(256) NOT NULL,
    first_name VARCHAR(256),
    last_name VARCHAR(256),
    active BOOLEAN DEFAULT true,
    email_verified BOOLEAN DEFAULT false,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    created_by VARCHAR(64),
    updated_by VARCHAR(64)
);
```

**refresh_tokens** - Active refresh tokens (hashed with SHA256)
```sql
CREATE TABLE refresh_tokens (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) REFERENCES users(id) ON DELETE CASCADE,
    token VARCHAR(512) UNIQUE NOT NULL, -- Stores SHA256 hash (44 chars), NOT plain text
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    created_by_ip VARCHAR(45),
    revoked_at TIMESTAMPTZ,
    revoked_by_ip VARCHAR(45),
    replaced_by_token VARCHAR(512), -- Stores hash of new token (token rotation)
    device_info TEXT
);

-- Security Note: Tokens are hashed with SHA256 before storage
-- Client receives 88-char Base64 token, database stores 44-char hash
```

**login_sessions** - Active user sessions
```sql
CREATE TABLE login_sessions (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) REFERENCES users(id) ON DELETE CASCADE,
    session_token VARCHAR(512) UNIQUE NOT NULL,
    refresh_token_id VARCHAR(64),
    ip_address VARCHAR(45),
    user_agent TEXT,
    device_info VARCHAR(256),
    login_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    last_activity_at TIMESTAMPTZ,
    expires_at TIMESTAMPTZ,
    active BOOLEAN DEFAULT true
);
```

#### Authorization Tables

**roles** - System roles
```sql
CREATE TABLE roles (
    id VARCHAR(64) PRIMARY KEY,
    name VARCHAR(64) UNIQUE NOT NULL,
    description TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    created_by VARCHAR(64),
    updated_by VARCHAR(64)
);
```

**permissions** - Fine-grained permissions
```sql
CREATE TABLE permissions (
    id VARCHAR(64) PRIMARY KEY,
    resource VARCHAR(64) NOT NULL,
    action VARCHAR(64) NOT NULL,
    description TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(resource, action)
);
```

**user_roles** - User-Role relationships
```sql
CREATE TABLE user_roles (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) REFERENCES users(id) ON DELETE CASCADE,
    role_id VARCHAR(64) REFERENCES roles(id) ON DELETE CASCADE,
    assigned_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    assigned_by VARCHAR(64) REFERENCES users(id),
    UNIQUE(user_id, role_id)
);
```

**role_permissions** - Role-Permission relationships
```sql
CREATE TABLE role_permissions (
    id VARCHAR(64) PRIMARY KEY,
    role_id VARCHAR(64) REFERENCES roles(id) ON DELETE CASCADE,
    permission_id VARCHAR(64) REFERENCES permissions(id) ON DELETE CASCADE,
    granted_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    granted_by VARCHAR(64) REFERENCES users(id),
    UNIQUE(role_id, permission_id)
);
```

**user_permissions** - Direct user permissions
```sql
CREATE TABLE user_permissions (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) REFERENCES users(id) ON DELETE CASCADE,
    permission_id VARCHAR(64) REFERENCES permissions(id) ON DELETE CASCADE,
    granted_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    granted_by VARCHAR(64) REFERENCES users(id),
    UNIQUE(user_id, permission_id)
);
```

### CQRS Implementation

#### Commands (Write Operations)

**LoginCommand** - User authentication
```csharp
// Command
public class LoginCommand
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public string DeviceInfo { get; set; } = string.Empty;
}

// Handler
public class LoginCommandHandler
{
    private readonly IAuthDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;
    private readonly IAuditService _auditService;

    public async Task<LoginResult> HandleAsync(LoginCommand command)
    {
        // 1. Find user by username or email
        var user = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.Username == command.Username ||
                u.Email == command.Username);

        if (user == null || !user.Active)
            return LoginResult.Failed("Invalid credentials");

        // 2. Verify password
        if (!_passwordHasher.VerifyPassword(command.Password, user.PasswordHash))
        {
            await _auditService.LogLoginAttempt(
                userId: user.Id,
                success: false,
                reason: "Invalid password");
            return LoginResult.Failed("Invalid credentials");
        }

        // 3. Generate tokens
        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = _jwtService.GenerateRefreshToken();

        // 4. Hash and store refresh token
        var refreshTokenHash = _tokenHasher.HashToken(refreshToken);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenHash, // Store hash, not plain text
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        _context.RefreshTokens.Add(refreshTokenEntity);

        // 5. Create login session
        var session = new LoginSession
        {
            UserId = user.Id,
            SessionToken = Guid.NewGuid().ToString(),
            IpAddress = command.IpAddress,
            UserAgent = command.UserAgent,
            DeviceInfo = command.DeviceInfo,
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };
        _context.LoginSessions.Add(session);

        // 6. Log successful login
        await _auditService.LogLoginAttempt(
            userId: user.Id,
            success: true);

        await _context.SaveChangesAsync();

        return LoginResult.Success(accessToken, refreshToken, user);
    }
}
```

**RegisterCommand** - User registration
```csharp
public class RegisterCommand
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

public class RegisterCommandHandler
{
    private readonly IAuthDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;

    public async Task<RegisterResult> HandleAsync(RegisterCommand command)
    {
        // 1. Check if username/email already exists
        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.Username == command.Username ||
                u.Email == command.Email);

        if (existingUser != null)
            return RegisterResult.Failed("Username or email already exists");

        // 2. Hash password
        var passwordHash = _passwordHasher.HashPassword(command.Password);

        // 3. Create user entity (ID will be auto-generated by trigger)
        var user = new User
        {
            Username = command.Username,
            Email = command.Email,
            PasswordHash = passwordHash,
            FirstName = command.FirstName,
            LastName = command.LastName,
            Active = true,
            EmailVerified = false
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // 4. Assign default role (e.g., "User")
        var defaultRole = await _context.Roles
            .FirstOrDefaultAsync(r => r.Name == "User");

        if (defaultRole != null)
        {
            var userRole = new UserRole
            {
                UserId = user.Id,
                RoleId = defaultRole.Id
            };
            _context.UserRoles.Add(userRole);
            await _context.SaveChangesAsync();
        }

        // 5. Generate tokens
        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = _jwtService.GenerateRefreshToken();

        return RegisterResult.Success(accessToken, refreshToken, user);
    }
}
```

#### Queries (Read Operations)

**GetUserPermissionsQuery** - Get all user permissions
```csharp
public class GetUserPermissionsQuery
{
    public string UserId { get; set; } = string.Empty;
}

public class GetUserPermissionsQueryHandler
{
    private readonly IPermissionService _permissionService;

    public async Task<PermissionsResult> HandleAsync(GetUserPermissionsQuery query)
    {
        // Get aggregated permissions (role + direct permissions)
        var permissions = await _permissionService
            .GetUserPermissionsAsync(query.UserId);

        return PermissionsResult.Success(permissions);
    }
}
```

**CheckPermissionQuery** - Check if user has permission
```csharp
public class CheckPermissionQuery
{
    public string UserId { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
}

public class CheckPermissionQueryHandler
{
    private readonly IPermissionService _permissionService;

    public async Task<PermissionCheckResult> HandleAsync(CheckPermissionQuery query)
    {
        var hasPermission = await _permissionService.HasPermissionAsync(
            query.UserId,
            query.Resource,
            query.Action);

        return new PermissionCheckResult
        {
            Success = true,
            HasPermission = hasPermission
        };
    }
}
```

### Auth Services Implementation

#### RefreshTokenHasher (SHA256)

```csharp
public interface IRefreshTokenHasher
{
    string HashToken(string token);
    bool VerifyToken(string token, string hashedToken);
}

public class RefreshTokenHasher : IRefreshTokenHasher
{
    /// <summary>
    /// Hash refresh token ด้วย SHA256
    /// </summary>
    public string HashToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            throw new ArgumentException("Token cannot be null or empty");

        using var sha256 = SHA256.Create();
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var hashBytes = sha256.ComputeHash(tokenBytes);

        // Convert to Base64 for storage (44 characters)
        return Convert.ToBase64String(hashBytes);
    }

    /// <summary>
    /// Verify refresh token กับ hash ที่เก็บไว้
    /// Uses constant-time comparison to prevent timing attacks
    /// </summary>
    public bool VerifyToken(string token, string hashedToken)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(hashedToken))
            return false;

        try
        {
            var computedHash = HashToken(token);

            // Use constant-time comparison to prevent timing attacks
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computedHash),
                Encoding.UTF8.GetBytes(hashedToken)
            );
        }
        catch
        {
            return false;
        }
    }
}
```

**Security Benefits:**
- ✅ **Database Breach Protection**: If database is compromised, attackers cannot use stored hashes
- ✅ **Timing Attack Prevention**: Constant-time comparison prevents timing-based attacks
- ✅ **One-way Hashing**: SHA256 cannot be reversed to get original token
- ✅ **Fast Performance**: SHA256 is very fast for verification

**Token Flow:**
1. **Generate**: Server creates 64-byte random token → Base64 encode (88 chars)
2. **Hash**: Server hashes with SHA256 → Base64 encode (44 chars)
3. **Store**: Only hash stored in database
4. **Return**: Plain text token sent to client
5. **Verify**: Client sends plain token → Server hashes → Compare with stored hash

#### PasswordHasher (BCrypt)

```csharp
public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}

public class PasswordHasher : IPasswordHasher
{
    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    }

    public bool VerifyPassword(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch
        {
            return false;
        }
    }
}
```

#### JwtService

```csharp
public interface IJwtService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    ClaimsPrincipal? ValidateToken(string token);
}

public class JwtService : IJwtService
{
    private readonly IConfiguration _configuration;

    public string GenerateAccessToken(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("first_name", user.FirstName ?? ""),
            new Claim("last_name", user.LastName ?? "")
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var randomBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    public ClaimsPrincipal? ValidateToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Secret"]!);

        try
        {
            var principal = tokenHandler.ValidateToken(token,
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ClockSkew = TimeSpan.Zero
                },
                out _);

            return principal;
        }
        catch
        {
            return null;
        }
    }
}
```

#### PermissionService

```csharp
public interface IPermissionService
{
    Task<List<Permission>> GetUserPermissionsAsync(string userId);
    Task<bool> HasPermissionAsync(string userId, string resource, string action);
}

public class PermissionService : IPermissionService
{
    private readonly IAuthDbContext _context;

    public async Task<List<Permission>> GetUserPermissionsAsync(string userId)
    {
        // Get permissions from roles
        var rolePermissions = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission)
            .ToListAsync();

        // Get direct user permissions
        var userPermissions = await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .Select(up => up.Permission)
            .ToListAsync();

        // Combine and remove duplicates
        return rolePermissions
            .Concat(userPermissions)
            .GroupBy(p => p.Id)
            .Select(g => g.First())
            .ToList();
    }

    public async Task<bool> HasPermissionAsync(
        string userId,
        string resource,
        string action)
    {
        // Check role permissions
        var hasRolePermission = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions)
            .AnyAsync(rp =>
                rp.Permission.Resource == resource &&
                rp.Permission.Action == action);

        if (hasRolePermission)
            return true;

        // Check direct user permissions
        var hasUserPermission = await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .AnyAsync(up =>
                up.Permission.Resource == resource &&
                up.Permission.Action == action);

        return hasUserPermission;
    }
}
```

### Frontend Integration

#### Auth Service (TypeScript)

```typescript
// frontend/apps/fo/src/lib/auth.ts

interface LoginRequest {
  username: string;
  password: string;
  ipAddress?: string;
  userAgent?: string;
  deviceInfo?: string;
}

interface AuthResponse {
  success: boolean;
  accessToken?: string;
  refreshToken?: string;
  user?: User;
  message?: string;
}

class AuthService {
  private baseUrl = `${process.env.NEXT_PUBLIC_API_URL}/api/auth`;

  async login(credentials: LoginRequest): Promise<AuthResponse> {
    const enrichedCredentials = {
      ...credentials,
      ipAddress: credentials.ipAddress || '',
      userAgent: window.navigator.userAgent,
      deviceInfo: this.getDeviceInfo(),
    };

    const response = await fetch(`${this.baseUrl}/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(enrichedCredentials),
    });

    const data = await response.json();

    if (data.success && data.accessToken) {
      this.storeTokens(data.accessToken, data.refreshToken || '');
      this.storeUser(data.user);
    }

    return data;
  }

  async refreshToken(): Promise<AuthResponse | null> {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) return null;

    try {
      const response = await fetch(`${this.baseUrl}/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          refreshToken,
          ipAddress: '',
          deviceInfo: this.getDeviceInfo(),
        }),
      });

      const data = await response.json();

      if (data.success && data.accessToken) {
        this.storeTokens(data.accessToken, data.refreshToken || refreshToken);
      }

      return data;
    } catch (error) {
      this.clearAuth();
      return null;
    }
  }

  private storeTokens(accessToken: string, refreshToken: string): void {
    localStorage.setItem('access_token', accessToken);
    localStorage.setItem('refresh_token', refreshToken);
  }

  private getDeviceInfo(): string {
    const { userAgent } = window.navigator;
    const isMobile = /Mobile|Android|iPhone|iPad/i.test(userAgent);
    return `${window.navigator.platform} - ${isMobile ? 'Mobile' : 'Desktop'}`;
  }
}

export const authService = new AuthService();
```

### Entity Framework Configuration

**ProcureFreshDbContext**
```csharp
public class ProcureFreshDbContext : DbContext, IAuthDbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<Permission> Permissions { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<RolePermission> RolePermissions { get; set; }
    public DbSet<UserPermission> UserPermissions { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<LoginSession> LoginSessions { get; set; }
    public DbSet<LoginHistory> LoginHistories { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unique constraints for junction tables
        modelBuilder.Entity<UserRole>()
            .HasIndex(ur => new { ur.UserId, ur.RoleId })
            .IsUnique();

        modelBuilder.Entity<RolePermission>()
            .HasIndex(rp => new { rp.RoleId, rp.PermissionId })
            .IsUnique();

        modelBuilder.Entity<UserPermission>()
            .HasIndex(up => new { up.UserId, up.PermissionId })
            .IsUnique();

        // Additional indexes
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email).IsUnique();
    }
}
```

### Security Best Practices

1. **Password Security**:
   - BCrypt hashing with work factor 12
   - Never store plain text passwords
   - Password complexity requirements in validation

2. **Token Security**:
   - Short-lived access tokens (1 hour)
   - Long-lived refresh tokens (30 days)
   - **Refresh tokens hashed with SHA256** before storage
   - Refresh tokens can be revoked instantly
   - Token rotation on each refresh (old token invalidated)
   - Constant-time comparison prevents timing attacks

3. **Session Management**:
   - Track device info, IP, and user agent
   - Support multiple concurrent sessions
   - Session expiration and auto-cleanup
   - Track last activity for idle timeout

4. **Audit Trail**:
   - Log all authentication attempts (success/failure)
   - Log authorization checks
   - Track who granted permissions
   - Immutable audit logs

5. **Permission Design**:
   - Resource-Action model (e.g., "orders:create", "products:read")
   - Role-based permissions for common groups
   - User-level permissions for exceptions
   - Permission aggregation (role + user)

---

## Recommended Backend Structure

### Architecture Overview

ProcureFresh backend uses **Clean Architecture with Domain-Driven Design (DDD)** principles, optimized for:
- ✅ Mobile offline-first synchronization
- ✅ Complex business flow automation
- ✅ Multi-tenant support (future)
- ✅ High scalability and maintainability

### Recommended Architecture Pattern

**Clean Architecture Layers**:
```
┌─────────────────────────────────────────────────────────────┐
│                      API Layer                              │
│  (Endpoints, Controllers, Middleware, SignalR Hubs)         │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│                   Application Layer                         │
│  (Use Cases, DTOs, Commands/Queries, Sync Services)         │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│                    Domain Layer                             │
│  (Entities, Value Objects, Domain Services, Events)         │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│                 Infrastructure Layer                        │
│  (EF Core, Repositories, External Services, Logging)        │
└─────────────────────────────────────────────────────────────┘
```

---

### Complete Project Structure

```
backend/api/
│
├── PCF.API/                      # API Layer (Entry Point)
│   ├── Program.cs                         # Application entry point
│   ├── appsettings.json                   # Configuration
│   ├── appsettings.Development.json
│   │
│   ├── Endpoints/                         # Minimal API Endpoints
│   │   ├── Orders/
│   │   │   ├── CustomerOrderEndpoints.cs  # Customer order APIs
│   │   │   ├── PurchaseOrderEndpoints.cs  # Purchase order APIs
│   │   │   └── DeliveryEndpoints.cs       # Delivery APIs
│   │   ├── Inventory/
│   │   │   ├── ProductEndpoints.cs        # Product CRUD
│   │   │   ├── StockEndpoints.cs          # Stock management
│   │   │   └── WarehouseEndpoints.cs      # Warehouse APIs
│   │   ├── Sync/
│   │   │   ├── SyncEndpoints.cs           # Sync operations
│   │   │   ├── ConflictEndpoints.cs       # Conflict resolution
│   │   │   └── QueueEndpoints.cs          # Sync queue management
│   │   ├── Reports/
│   │   │   └── ReportEndpoints.cs         # Report generation
│   │   ├── Master/
│   │   │   ├── CustomerEndpoints.cs       # Customer master
│   │   │   ├── SupplierEndpoints.cs       # Supplier master
│   │   │   └── UOMEndpoints.cs            # UOM master
│   │   └── System/
│   │       ├── HealthEndpoints.cs         # Health check
│   │       └── LogEndpoints.cs            # Logging APIs
│   │
│   ├── Middleware/                        # Custom middleware
│   │   ├── ExceptionHandlingMiddleware.cs # Global error handling
│   │   ├── RequestLoggingMiddleware.cs    # Request logging
│   │   ├── SyncConflictMiddleware.cs      # Detect sync conflicts
│   │   └── TenantResolutionMiddleware.cs  # Multi-tenant (future)
│   │
│   ├── Hubs/                              # SignalR real-time communication
│   │   ├── SyncHub.cs                     # Real-time sync notifications
│   │   └── NotificationHub.cs             # General notifications
│   │
│   ├── Filters/                           # API filters
│   │   ├── ValidationFilter.cs            # Input validation
│   │   └── SyncVersionFilter.cs           # Version conflict detection
│   │
│   └── Extensions/                        # Service registration extensions
│       ├── ServiceCollectionExtensions.cs # DI registration
│       ├── DatabaseExtensions.cs          # Database setup
│       └── AuthenticationExtensions.cs    # Auth setup
│
├── PCF.Application/              # Application Layer (Use Cases)
│   │
│   ├── Common/                            # Shared application code
│   │   ├── Interfaces/
│   │   │   ├── IApplicationDbContext.cs   # DB context interface
│   │   │   ├── IDateTime.cs               # Time abstraction
│   │   │   └── ICurrentUserService.cs     # Current user info
│   │   ├── Models/
│   │   │   ├── Result.cs                  # Operation result wrapper
│   │   │   ├── PaginatedList.cs           # Pagination helper
│   │   │   └── SyncMetadata.cs            # Sync tracking info
│   │   ├── Behaviors/                     # MediatR behaviors
│   │   │   ├── ValidationBehavior.cs      # FluentValidation
│   │   │   ├── LoggingBehavior.cs         # Request logging
│   │   │   └── TransactionBehavior.cs     # Unit of work
│   │   └── Mappings/
│   │       └── MappingProfile.cs          # AutoMapper profiles
│   │
│   ├── Orders/                            # Order management use cases
│   │   ├── CustomerOrders/
│   │   │   ├── Commands/
│   │   │   │   ├── CreateCustomerOrder/
│   │   │   │   │   ├── CreateCustomerOrderCommand.cs
│   │   │   │   │   ├── CreateCustomerOrderCommandHandler.cs
│   │   │   │   │   └── CreateCustomerOrderCommandValidator.cs
│   │   │   │   ├── UpdateCustomerOrder/
│   │   │   │   ├── DeleteCustomerOrder/
│   │   │   │   └── SyncCustomerOrder/    # Sync from mobile
│   │   │   │       ├── SyncCustomerOrderCommand.cs
│   │   │   │       └── SyncCustomerOrderCommandHandler.cs
│   │   │   ├── Queries/
│   │   │   │   ├── GetCustomerOrders/
│   │   │   │   │   ├── GetCustomerOrdersQuery.cs
│   │   │   │   │   └── GetCustomerOrdersQueryHandler.cs
│   │   │   │   ├── GetCustomerOrderById/
│   │   │   │   └── GetCustomerOrderChanges/  # For sync
│   │   │   │       ├── GetCustomerOrderChangesQuery.cs
│   │   │   │       └── GetCustomerOrderChangesQueryHandler.cs
│   │   │   └── DTOs/
│   │   │       ├── CustomerOrderDto.cs
│   │   │       ├── CustomerOrderLineDto.cs
│   │   │       └── CustomerOrderSyncDto.cs
│   │   │
│   │   ├── PurchaseRequisitions/
│   │   │   ├── Commands/
│   │   │   │   ├── GeneratePR/           # Auto PR generation
│   │   │   │   │   ├── GeneratePRCommand.cs
│   │   │   │   │   └── GeneratePRCommandHandler.cs
│   │   │   │   ├── ApprovePR/
│   │   │   │   └── ConvertPRToPO/        # Convert to PO
│   │   │   ├── Queries/
│   │   │   └── DTOs/
│   │   │
│   │   ├── PurchaseOrders/
│   │   │   ├── Commands/
│   │   │   │   ├── CreatePurchaseOrder/
│   │   │   │   ├── UpdatePurchaseOrder/
│   │   │   │   └── ReceiveGoods/         # GRN creation
│   │   │   ├── Queries/
│   │   │   └── DTOs/
│   │   │
│   │   └── Deliveries/
│   │       ├── Commands/
│   │       │   ├── CreateDeliveryOrder/
│   │       │   ├── AllocateStock/        # Stock allocation
│   │       │   └── CompleteDelivery/
│   │       ├── Queries/
│   │       └── DTOs/
│   │
│   ├── Inventory/                         # Inventory management
│   │   ├── Products/
│   │   │   ├── Commands/
│   │   │   │   ├── CreateProduct/
│   │   │   │   ├── UpdateProduct/
│   │   │   │   └── SyncProduct/          # Mobile sync
│   │   │   ├── Queries/
│   │   │   │   ├── GetProducts/
│   │   │   │   ├── GetProductById/
│   │   │   │   └── GetProductChanges/    # For sync
│   │   │   └── DTOs/
│   │   │
│   │   ├── Stock/
│   │   │   ├── Commands/
│   │   │   │   ├── AdjustStock/
│   │   │   │   ├── TransferStock/
│   │   │   │   └── ReceiveStock/         # From GRN
│   │   │   ├── Queries/
│   │   │   │   ├── GetStockByProduct/
│   │   │   │   ├── GetAvailableStock/    # For PR generation
│   │   │   │   └── GetStockMovements/
│   │   │   └── DTOs/
│   │   │
│   │   └── Warehouses/
│   │       ├── Commands/
│   │       ├── Queries/
│   │       └── DTOs/
│   │
│   ├── Sync/                              # Synchronization services
│   │   ├── Commands/
│   │   │   ├── ProcessSyncQueue/
│   │   │   │   ├── ProcessSyncQueueCommand.cs
│   │   │   │   └── ProcessSyncQueueCommandHandler.cs
│   │   │   ├── ResolveSyncConflict/
│   │   │   │   ├── ResolveSyncConflictCommand.cs
│   │   │   │   └── ResolveSyncConflictCommandHandler.cs
│   │   │   └── BulkSync/                 # Batch sync from mobile
│   │   │       ├── BulkSyncCommand.cs
│   │   │       └── BulkSyncCommandHandler.cs
│   │   ├── Queries/
│   │   │   ├── GetPendingSyncItems/
│   │   │   ├── GetSyncConflicts/
│   │   │   └── GetEntityChanges/         # Changed since timestamp
│   │   │       ├── GetEntityChangesQuery.cs
│   │   │       └── GetEntityChangesQueryHandler.cs
│   │   ├── Services/
│   │   │   ├── ISyncService.cs
│   │   │   ├── SyncService.cs            # Core sync logic
│   │   │   ├── IConflictResolver.cs
│   │   │   ├── ConflictResolver.cs       # Conflict resolution strategies
│   │   │   └── SyncQueueProcessor.cs     # Background queue processing
│   │   └── DTOs/
│   │       ├── SyncRequestDto.cs
│   │       ├── SyncResponseDto.cs
│   │       ├── SyncConflictDto.cs
│   │       └── EntityChangeDto.cs
│   │
│   ├── Reports/                           # Report generation
│   │   ├── Queries/
│   │   │   ├── GetOrderMatrix/           # Product x Customer matrix
│   │   │   │   ├── GetOrderMatrixQuery.cs
│   │   │   │   └── GetOrderMatrixQueryHandler.cs
│   │   │   ├── GetStockReport/
│   │   │   └── GetDeliverySchedule/
│   │   ├── Services/
│   │   │   ├── IReportGenerator.cs
│   │   │   ├── ExcelReportGenerator.cs   # Excel export
│   │   │   ├── PdfReportGenerator.cs     # PDF export
│   │   │   └── CsvReportGenerator.cs     # CSV export
│   │   └── DTOs/
│   │       └── OrderMatrixDto.cs
│   │
│   ├── Master/                            # Master data management
│   │   ├── Customers/
│   │   │   ├── Commands/
│   │   │   ├── Queries/
│   │   │   └── DTOs/
│   │   ├── Suppliers/
│   │   ├── UOMs/
│   │   └── Locations/
│   │
│   └── Logging/                           # Backend logging
│       ├── Commands/
│       │   ├── LogAction/
│       │   ├── LogError/
│       │   └── LogSync/
│       ├── Queries/
│       │   ├── GetActionLogs/
│       │   └── GetErrorLogs/
│       └── DTOs/
│
├── PCF.Domain/                   # Domain Layer (Business Logic)
│   │
│   ├── Common/                            # Shared domain code
│   │   ├── BaseEntity.cs                  # Base entity class
│   │   ├── BaseAuditableEntity.cs         # With audit fields
│   │   ├── BaseSyncEntity.cs              # With sync metadata
│   │   ├── ValueObject.cs                 # Base value object
│   │   ├── IAggregateRoot.cs              # Aggregate root marker
│   │   └── DomainEvent.cs                 # Domain events base
│   │
│   ├── Entities/                          # Domain entities
│   │   ├── Orders/
│   │   │   ├── SalesOrder.cs              # Aggregate root
│   │   │   ├── SalesOrderLine.cs          # Entity
│   │   │   ├── PurchaseRequisition.cs     # Aggregate root
│   │   │   ├── PurchaseRequisitionLine.cs
│   │   │   ├── PurchaseOrder.cs           # Aggregate root
│   │   │   ├── PurchaseOrderLine.cs
│   │   │   ├── DeliveryOrder.cs           # Aggregate root
│   │   │   └── DeliveryOrderLine.cs
│   │   ├── Inventory/
│   │   │   ├── Product.cs                 # Aggregate root
│   │   │   ├── ProductUOM.cs              # Entity
│   │   │   ├── Warehouse.cs               # Aggregate root
│   │   │   ├── StockLot.cs                # Entity
│   │   │   └── StockMove.cs               # Entity
│   │   ├── Master/
│   │   │   ├── Customer.cs                # Aggregate root
│   │   │   ├── Supplier.cs                # Aggregate root
│   │   │   ├── UOM.cs                     # Aggregate root
│   │   │   └── Location.cs                # Aggregate root
│   │   ├── Sync/
│   │   │   ├── SyncQueue.cs               # Sync queue items
│   │   │   ├── SyncConflict.cs            # Conflict records
│   │   │   └── SyncLog.cs                 # Sync history
│   │   └── Logging/
│   │       ├── ActionLog.cs
│   │       ├── ApiLog.cs
│   │       ├── ErrorLog.cs
│   │       └── SessionLog.cs
│   │
│   ├── ValueObjects/                      # Value objects
│   │   ├── Money.cs                       # Money value object
│   │   ├── Quantity.cs                    # Quantity with UOM
│   │   ├── Address.cs                     # Address value object
│   │   └── DateRange.cs                   # Date range
│   │
│   ├── Enums/                             # Enumerations
│   │   ├── OrderStatus.cs                 # Order statuses
│   │   ├── StockMoveType.cs               # IN, OUT, ADJ, TRN
│   │   ├── SyncStatus.cs                  # Sync statuses
│   │   ├── ConflictResolution.cs          # Resolution strategies
│   │   └── OperationMode.cs               # Hybrid, Online, Offline
│   │
│   ├── Events/                            # Domain events
│   │   ├── Orders/
│   │   │   ├── SalesOrderCreatedEvent.cs
│   │   │   ├── PRGeneratedEvent.cs        # Trigger notifications
│   │   │   └── DeliveryCompletedEvent.cs
│   │   ├── Inventory/
│   │   │   ├── StockReceivedEvent.cs
│   │   │   ├── StockAllocatedEvent.cs
│   │   │   └── StockLowEvent.cs           # Low stock alert
│   │   └── Sync/
│   │       ├── SyncConflictDetectedEvent.cs
│   │       └── SyncCompletedEvent.cs
│   │
│   ├── Services/                          # Domain services
│   │   ├── IPRGenerationService.cs        # PR auto-generation logic
│   │   ├── PRGenerationService.cs
│   │   ├── IStockAllocationService.cs     # FIFO/AVG logic
│   │   ├── StockAllocationService.cs
│   │   ├── ICostCalculationService.cs     # Cost calculation
│   │   ├── CostCalculationService.cs
│   │   └── IKeyGenerationService.cs       # Key generation
│   │
│   ├── Specifications/                    # Specification pattern
│   │   ├── OrderSpecifications.cs         # Order queries
│   │   └── StockSpecifications.cs         # Stock queries
│   │
│   └── Exceptions/                        # Domain exceptions
│       ├── InsufficientStockException.cs
│       ├── InvalidOrderException.cs
│       ├── SyncConflictException.cs
│       └── DomainException.cs             # Base exception
│
├── PCF.Infrastructure/           # Infrastructure Layer
│   │
│   ├── Data/                              # Database access
│   │   ├── ProcureFreshDbContext.cs       # EF Core DbContext
│   │   ├── Configurations/                # Entity configurations
│   │   │   ├── Orders/
│   │   │   │   ├── SalesOrderConfiguration.cs
│   │   │   │   ├── PurchaseOrderConfiguration.cs
│   │   │   │   └── DeliveryOrderConfiguration.cs
│   │   │   ├── Inventory/
│   │   │   │   ├── ProductConfiguration.cs
│   │   │   │   ├── StockLotConfiguration.cs
│   │   │   │   └── WarehouseConfiguration.cs
│   │   │   ├── Master/
│   │   │   │   ├── CustomerConfiguration.cs
│   │   │   │   └── SupplierConfiguration.cs
│   │   │   └── Sync/
│   │   │       ├── SyncQueueConfiguration.cs
│   │   │       └── SyncConflictConfiguration.cs
│   │   ├── Interceptors/                  # EF Core interceptors
│   │   │   ├── AuditableEntityInterceptor.cs  # Auto audit fields
│   │   │   ├── SoftDeleteInterceptor.cs       # Soft delete
│   │   │   └── SyncMetadataInterceptor.cs     # Auto sync fields
│   │   ├── Migrations/                    # EF Core migrations
│   │   └── Seeders/                       # Data seeding
│   │       ├── MasterDataSeeder.cs
│   │       └── TestDataSeeder.cs
│   │
│   ├── Repositories/                      # Repository implementations
│   │   ├── BaseRepository.cs              # Generic repository
│   │   ├── OrderRepository.cs
│   │   ├── ProductRepository.cs
│   │   ├── StockRepository.cs
│   │   └── SyncRepository.cs              # Sync-specific queries
│   │
│   ├── Services/                          # Infrastructure services
│   │   ├── DateTimeService.cs             # System time
│   │   ├── CurrentUserService.cs          # User context
│   │   ├── EmailService.cs                # Email notifications
│   │   ├── SmsService.cs                  # SMS notifications
│   │   └── FileStorageService.cs          # File storage (reports)
│   │
│   ├── BackgroundJobs/                    # Background processing
│   │   ├── SyncQueueProcessorJob.cs       # Process sync queue
│   │   ├── PRGenerationJob.cs             # Auto PR generation
│   │   ├── StockAlertJob.cs               # Low stock alerts
│   │   └── LogCleanupJob.cs               # Old log cleanup
│   │
│   ├── SignalR/                           # Real-time communication
│   │   ├── SyncNotificationService.cs     # Push sync updates
│   │   └── StockUpdateService.cs          # Real-time stock updates
│   │
│   └── External/                          # External integrations
│       ├── PaymentGateway/
│       └── ShippingProvider/
│
└── PCF.Shared/                   # Shared code (used by all projects)
    ├── Constants/
    │   ├── ApiRoutes.cs                   # API route constants
    │   ├── CacheKeys.cs                   # Cache key constants
    │   └── ErrorCodes.cs                  # Error code constants
    ├── DTOs/                              # Shared DTOs
    │   └── HealthStatusDto.cs
    └── Utilities/
        ├── DateTimeHelper.cs
        └── ValidationHelper.cs
```

---

### Key Architectural Decisions

#### 1. CQRS Pattern (Command Query Responsibility Segregation)

**Why**: Separate read and write operations for better scalability and sync support.

**Implementation**:
- **Commands**: Create, Update, Delete, Sync operations
- **Queries**: Get, List, Search operations
- **MediatR**: Request/response pattern for loose coupling

**Example**:
```csharp
// Command (Write)
public class CreateProductCommand : IRequest<Result<string>>
{
    public string Name { get; set; }
    public string Description { get; set; }
    // Sync metadata
    public string? MobileId { get; set; }
    public DateTime ClientTimestamp { get; set; }
}

// Query (Read)
public class GetProductsQuery : IRequest<PaginatedList<ProductDto>>
{
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    // For mobile sync
    public DateTime? ChangedSince { get; set; }
}
```

---

#### 2. Repository Pattern with Specifications

**Why**: Abstract data access and support complex queries.

**Example**:
```csharp
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(string id);
    Task<List<T>> GetAllAsync();
    Task<List<T>> GetAsync(ISpecification<T> spec);
    Task<T> AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
}

// Usage with Specification
var lowStockProducts = await _productRepository.GetAsync(
    new ProductLowStockSpecification(minQuantity: 10)
);
```

---

#### 3. Domain Events for Loose Coupling

**Why**: Decouple business logic and enable async processing.

**Example**:
```csharp
// Domain Event
public class SalesOrderCreatedEvent : DomainEvent
{
    public string SalesOrderId { get; }
    public SalesOrderCreatedEvent(string salesOrderId)
    {
        SalesOrderId = salesOrderId;
    }
}

// Event Handler
public class GeneratePROnOrderCreatedHandler
    : INotificationHandler<SalesOrderCreatedEvent>
{
    public async Task Handle(SalesOrderCreatedEvent notification,
        CancellationToken cancellationToken)
    {
        // Automatically check stock and generate PR if needed
        await _prGenerationService.CheckAndGeneratePRAsync(
            notification.SalesOrderId
        );
    }
}
```

---

#### 4. Mobile Sync Architecture

**Key Components**:

**A. Sync Metadata (on every entity)**:
```csharp
public class BaseSyncEntity : BaseAuditableEntity
{
    public string? MobileId { get; set; }           // UUID from mobile
    public DateTime? ClientTimestamp { get; set; }  // Client's timestamp
    public DateTime ServerTimestamp { get; set; }   // Server's timestamp
    public int Version { get; set; }                // Optimistic concurrency
    public bool IsDeleted { get; set; }             // Soft delete
}
```

**B. Sync Endpoints**:
```
POST   /api/sync/push              # Mobile pushes changes
POST   /api/sync/pull              # Mobile pulls changes
GET    /api/sync/changes           # Get changes since timestamp
POST   /api/sync/resolve-conflict  # Resolve sync conflicts
GET    /api/sync/conflicts         # Get pending conflicts
```

**C. Conflict Resolution**:
```csharp
public enum ConflictResolutionStrategy
{
    ServerWins,      // Discard client changes
    ClientWins,      // Overwrite server
    NewestWins,      // Compare timestamps
    ManualResolve    // User decides
}
```

---

#### 5. Background Jobs (Hangfire)

**Why**: Process long-running tasks asynchronously.

**Jobs**:
1. **Sync Queue Processor**: Process offline changes from mobile
2. **Auto PR Generation**: Periodic check for low stock
3. **Stock Alerts**: Send notifications for low stock
4. **Report Generation**: Generate scheduled reports
5. **Log Cleanup**: Clean old logs

---

### API Design for Mobile

#### 1. RESTful Endpoints

**Master Data**:
```
GET    /api/products              # List products
GET    /api/products/{id}         # Get by ID
POST   /api/products              # Create
PUT    /api/products/{id}         # Update
DELETE /api/products/{id}         # Delete
GET    /api/products/changes      # Changes since timestamp (for sync)
```

**Sync Operations**:
```
POST   /api/sync/products/bulk    # Bulk sync from mobile
POST   /api/sync/products/{id}    # Single item sync
```

---

#### 2. Batch/Bulk Sync Support

**Request**:
```json
POST /api/sync/push
{
  "userId": "USER-001",
  "deviceId": "DEVICE-123",
  "timestamp": "2025-01-06T10:30:00Z",
  "changes": [
    {
      "entity": "Product",
      "operation": "CREATE",
      "mobileId": "uuid-mobile-123",
      "data": { "name": "New Product", "price": 100 },
      "clientTimestamp": "2025-01-06T10:25:00Z"
    },
    {
      "entity": "SalesOrder",
      "operation": "UPDATE",
      "serverId": "SO-001",
      "mobileId": "uuid-mobile-456",
      "data": { "status": "CONFIRMED" },
      "version": 2,
      "clientTimestamp": "2025-01-06T10:28:00Z"
    }
  ]
}
```

**Response**:
```json
{
  "success": true,
  "processed": 2,
  "conflicts": [
    {
      "entity": "SalesOrder",
      "serverId": "SO-001",
      "mobileId": "uuid-mobile-456",
      "reason": "VERSION_MISMATCH",
      "serverVersion": 3,
      "clientVersion": 2,
      "serverData": { "status": "SHIPPED" },
      "clientData": { "status": "CONFIRMED" }
    }
  ],
  "serverTimestamp": "2025-01-06T10:30:05Z"
}
```

---

#### 3. Delta Sync (Pull Changes)

**Request**:
```
GET /api/sync/changes?since=2025-01-06T09:00:00Z&entities=Product,SalesOrder
```

**Response**:
```json
{
  "serverTimestamp": "2025-01-06T10:30:00Z",
  "changes": {
    "products": [
      {
        "id": "PROD-001",
        "operation": "UPDATE",
        "data": { "name": "Updated Product", "price": 150 },
        "version": 5,
        "serverTimestamp": "2025-01-06T10:15:00Z"
      }
    ],
    "salesOrders": [
      {
        "id": "SO-002",
        "operation": "DELETE",
        "serverTimestamp": "2025-01-06T10:20:00Z"
      }
    ]
  }
}
```

---

### Database Considerations

#### 1. Indexes for Sync Performance

```sql
-- Sync queries (get changes since timestamp)
CREATE INDEX idx_product_sync ON product(server_timestamp, is_deleted);
CREATE INDEX idx_sales_order_sync ON sales_order(server_timestamp, is_deleted);

-- Mobile ID lookups
CREATE INDEX idx_product_mobile_id ON product(mobile_id) WHERE mobile_id IS NOT NULL;

-- Conflict resolution
CREATE INDEX idx_sync_conflict_status ON sync_conflict(status, created_at);
```

---

#### 2. Soft Delete Support

All entities should support soft delete for sync:
```sql
ALTER TABLE product ADD COLUMN is_deleted BOOLEAN DEFAULT FALSE;
ALTER TABLE sales_order ADD COLUMN is_deleted BOOLEAN DEFAULT FALSE;

-- Query only active records
SELECT * FROM product WHERE is_deleted = FALSE;
```

---

### Testing Strategy

```
ProcureFresh.UnitTests/
├── Application.Tests/         # Use case tests
├── Domain.Tests/              # Business logic tests
└── Infrastructure.Tests/      # Repository tests

ProcureFresh.IntegrationTests/
├── API.Tests/                 # API endpoint tests
├── Sync.Tests/                # Sync scenario tests
└── BackgroundJobs.Tests/      # Job tests
```

---

### Summary: Architecture Benefits

| Benefit | How It's Achieved |
|---------|-------------------|
| **Mobile Offline Support** | Sync metadata on all entities, conflict resolution, delta sync |
| **Business Flow Automation** | Domain events trigger PR generation, stock allocation |
| **Scalability** | CQRS separates reads/writes, background jobs for heavy tasks |
| **Maintainability** | Clean Architecture, separation of concerns, DDD patterns |
| **Testability** | Dependency injection, repository pattern, domain logic isolation |
| **Real-time Updates** | SignalR hubs push notifications to mobile apps |
| **Multi-tenant Ready** | Tenant resolution middleware, tenant-aware queries (future) |

---

## Recommended Frontend Structure

### Architecture Overview

ProcureFresh frontend uses **Next.js 14+ with TypeScript** and **Feature-Based Architecture**, optimized for:
- ✅ Modern React patterns (Server Components, Client Components)
- ✅ Type-safe API integration with backend
- ✅ Business flow-oriented UI organization
- ✅ Shared component library
- ✅ Performance optimization (SSR, ISR, RSC)

### Technology Stack

**Core Framework**:
- **Next.js 14+** - App Router, Server Components, Server Actions
- **TypeScript 5+** - Full type safety
- **React 18+** - Latest React features

**State Management**:
- **TanStack Query (React Query)** - Server state management, caching
- **Zustand** - Client state management (lightweight)

**UI Framework**:
- **Tailwind CSS** - Utility-first CSS
- **shadcn/ui** - Headless UI components (Radix UI based)
- **Lucide React** - Icon library

**Form Handling**:
- **React Hook Form** - Performant form handling
- **Zod** - Schema validation

**Data Visualization**:
- **Recharts** - Charts for reports
- **TanStack Table** - Advanced data tables

**Internationalization**:
- **next-intl** - i18n for Thai/English

**Development Tools**:
- **ESLint** - Code linting
- **Prettier** - Code formatting
- **Husky** - Git hooks

---

### Project Structure

```
frontend/
│
├── apps/                                   # Monorepo apps
│   ├── backoffice/                         # Back Office App
│   │   ├── src/
│   │   │   ├── app/                        # Next.js App Router
│   │   │   │   ├── (auth)/                # Auth routes group
│   │   │   │   │   ├── login/
│   │   │   │   │   │   └── page.tsx
│   │   │   │   │   └── layout.tsx
│   │   │   │   │
│   │   │   │   ├── (dashboard)/           # Dashboard routes group
│   │   │   │   │   ├── layout.tsx         # Dashboard layout
│   │   │   │   │   ├── page.tsx           # Dashboard home
│   │   │   │   │   │
│   │   │   │   │   ├── orders/            # Order management
│   │   │   │   │   │   ├── customer-orders/
│   │   │   │   │   │   │   ├── page.tsx          # List page
│   │   │   │   │   │   │   ├── [id]/
│   │   │   │   │   │   │   │   ├── page.tsx      # Detail page
│   │   │   │   │   │   │   │   └── edit/
│   │   │   │   │   │   │   │       └── page.tsx  # Edit page
│   │   │   │   │   │   │   └── new/
│   │   │   │   │   │   │       └── page.tsx      # Create page
│   │   │   │   │   │   │
│   │   │   │   │   │   ├── purchase-requisitions/
│   │   │   │   │   │   │   ├── page.tsx          # PR list
│   │   │   │   │   │   │   ├── [id]/
│   │   │   │   │   │   │   │   ├── page.tsx      # PR detail
│   │   │   │   │   │   │   │   └── approve/
│   │   │   │   │   │   │   │       └── page.tsx  # Approve PR
│   │   │   │   │   │   │   └── generate/
│   │   │   │   │   │   │       └── page.tsx      # Auto generate PR
│   │   │   │   │   │   │
│   │   │   │   │   │   ├── purchase-orders/
│   │   │   │   │   │   │   ├── page.tsx
│   │   │   │   │   │   │   ├── [id]/
│   │   │   │   │   │   │   │   ├── page.tsx
│   │   │   │   │   │   │   │   └── receive/     # GRN
│   │   │   │   │   │   │   │       └── page.tsx
│   │   │   │   │   │   │   └── new/
│   │   │   │   │   │   │       └── page.tsx
│   │   │   │   │   │   │
│   │   │   │   │   │   └── deliveries/
│   │   │   │   │   │       ├── page.tsx
│   │   │   │   │   │       ├── [id]/
│   │   │   │   │   │       │   └── page.tsx
│   │   │   │   │   │       └── schedule/        # Delivery scheduler
│   │   │   │   │   │           └── page.tsx
│   │   │   │   │   │
│   │   │   │   │   ├── inventory/         # Inventory management
│   │   │   │   │   │   ├── products/
│   │   │   │   │   │   │   ├── page.tsx
│   │   │   │   │   │   │   ├── [id]/
│   │   │   │   │   │   │   │   ├── page.tsx
│   │   │   │   │   │   │   │   └── edit/
│   │   │   │   │   │   │   │       └── page.tsx
│   │   │   │   │   │   │   └── new/
│   │   │   │   │   │   │       └── page.tsx
│   │   │   │   │   │   │
│   │   │   │   │   │   ├── stock/
│   │   │   │   │   │   │   ├── page.tsx         # Stock overview
│   │   │   │   │   │   │   ├── lots/
│   │   │   │   │   │   │   │   └── page.tsx    # Stock lots
│   │   │   │   │   │   │   ├── movements/
│   │   │   │   │   │   │   │   └── page.tsx    # Stock movements
│   │   │   │   │   │   │   └── adjust/
│   │   │   │   │   │   │       └── page.tsx    # Stock adjustment
│   │   │   │   │   │   │
│   │   │   │   │   │   └── warehouses/
│   │   │   │   │   │       ├── page.tsx
│   │   │   │   │   │       └── [id]/
│   │   │   │   │   │           └── page.tsx
│   │   │   │   │   │
│   │   │   │   │   ├── reports/            # Reports
│   │   │   │   │   │   ├── page.tsx           # Reports hub
│   │   │   │   │   │   ├── order-matrix/
│   │   │   │   │   │   │   └── page.tsx      # Product x Customer matrix
│   │   │   │   │   │   ├── stock-report/
│   │   │   │   │   │   │   └── page.tsx
│   │   │   │   │   │   ├── delivery-schedule/
│   │   │   │   │   │   │   └── page.tsx
│   │   │   │   │   │   └── custom/
│   │   │   │   │   │       └── page.tsx      # Custom report builder
│   │   │   │   │   │
│   │   │   │   │   ├── master/             # Master data
│   │   │   │   │   │   ├── customers/
│   │   │   │   │   │   │   ├── page.tsx
│   │   │   │   │   │   │   ├── [id]/
│   │   │   │   │   │   │   │   └── page.tsx
│   │   │   │   │   │   │   └── new/
│   │   │   │   │   │   │       └── page.tsx
│   │   │   │   │   │   │
│   │   │   │   │   │   ├── suppliers/
│   │   │   │   │   │   │   ├── page.tsx
│   │   │   │   │   │   │   └── [id]/
│   │   │   │   │   │   │       └── page.tsx
│   │   │   │   │   │   │
│   │   │   │   │   │   ├── uoms/
│   │   │   │   │   │   │   └── page.tsx
│   │   │   │   │   │   │
│   │   │   │   │   │   └── locations/
│   │   │   │   │   │       └── page.tsx
│   │   │   │   │   │
│   │   │   │   │   └── settings/           # Settings
│   │   │   │   │       ├── page.tsx
│   │   │   │   │       ├── users/
│   │   │   │   │       │   └── page.tsx
│   │   │   │   │       ├── roles/
│   │   │   │   │       │   └── page.tsx
│   │   │   │   │       └── system/
│   │   │   │   │           └── page.tsx
│   │   │   │   │
│   │   │   │   ├── api/                    # API routes (if needed)
│   │   │   │   │   └── trpc/
│   │   │   │   │       └── [trpc]/
│   │   │   │   │           └── route.ts
│   │   │   │   │
│   │   │   │   ├── layout.tsx              # Root layout
│   │   │   │   ├── page.tsx                # Home redirect
│   │   │   │   ├── loading.tsx             # Loading UI
│   │   │   │   ├── error.tsx               # Error UI
│   │   │   │   └── not-found.tsx           # 404 page
│   │   │   │
│   │   │   ├── features/                   # Feature modules
│   │   │   │   ├── orders/
│   │   │   │   │   ├── components/
│   │   │   │   │   │   ├── customer-order-form.tsx
│   │   │   │   │   │   ├── customer-order-list.tsx
│   │   │   │   │   │   ├── customer-order-detail.tsx
│   │   │   │   │   │   ├── pr-generation-dialog.tsx
│   │   │   │   │   │   ├── po-form.tsx
│   │   │   │   │   │   ├── grn-form.tsx
│   │   │   │   │   │   └── delivery-scheduler.tsx
│   │   │   │   │   ├── hooks/
│   │   │   │   │   │   ├── use-customer-orders.ts
│   │   │   │   │   │   ├── use-purchase-requisitions.ts
│   │   │   │   │   │   ├── use-purchase-orders.ts
│   │   │   │   │   │   └── use-deliveries.ts
│   │   │   │   │   ├── api/
│   │   │   │   │   │   ├── customer-orders.api.ts
│   │   │   │   │   │   ├── purchase-requisitions.api.ts
│   │   │   │   │   │   ├── purchase-orders.api.ts
│   │   │   │   │   │   └── deliveries.api.ts
│   │   │   │   │   ├── types/
│   │   │   │   │   │   ├── customer-order.types.ts
│   │   │   │   │   │   ├── purchase-requisition.types.ts
│   │   │   │   │   │   └── purchase-order.types.ts
│   │   │   │   │   └── schemas/
│   │   │   │   │       ├── customer-order.schema.ts  # Zod schemas
│   │   │   │   │       └── purchase-order.schema.ts
│   │   │   │   │
│   │   │   │   ├── inventory/
│   │   │   │   │   ├── components/
│   │   │   │   │   │   ├── product-form.tsx
│   │   │   │   │   │   ├── product-list.tsx
│   │   │   │   │   │   ├── stock-lot-list.tsx
│   │   │   │   │   │   ├── stock-movement-table.tsx
│   │   │   │   │   │   └── stock-adjustment-form.tsx
│   │   │   │   │   ├── hooks/
│   │   │   │   │   │   ├── use-products.ts
│   │   │   │   │   │   ├── use-stock-lots.ts
│   │   │   │   │   │   └── use-stock-movements.ts
│   │   │   │   │   ├── api/
│   │   │   │   │   │   ├── products.api.ts
│   │   │   │   │   │   └── stock.api.ts
│   │   │   │   │   ├── types/
│   │   │   │   │   │   ├── product.types.ts
│   │   │   │   │   │   └── stock.types.ts
│   │   │   │   │   └── schemas/
│   │   │   │   │       └── product.schema.ts
│   │   │   │   │
│   │   │   │   ├── reports/
│   │   │   │   │   ├── components/
│   │   │   │   │   │   ├── order-matrix-report.tsx
│   │   │   │   │   │   ├── stock-report.tsx
│   │   │   │   │   │   ├── delivery-schedule-report.tsx
│   │   │   │   │   │   ├── report-filters.tsx
│   │   │   │   │   │   └── export-buttons.tsx      # Excel, PDF, CSV
│   │   │   │   │   ├── hooks/
│   │   │   │   │   │   ├── use-order-matrix.ts
│   │   │   │   │   │   └── use-export-report.ts
│   │   │   │   │   ├── api/
│   │   │   │   │   │   └── reports.api.ts
│   │   │   │   │   └── types/
│   │   │   │   │       └── report.types.ts
│   │   │   │   │
│   │   │   │   ├── master/
│   │   │   │   │   ├── components/
│   │   │   │   │   │   ├── customer-form.tsx
│   │   │   │   │   │   ├── supplier-form.tsx
│   │   │   │   │   │   └── uom-form.tsx
│   │   │   │   │   ├── hooks/
│   │   │   │   │   │   ├── use-customers.ts
│   │   │   │   │   │   ├── use-suppliers.ts
│   │   │   │   │   │   └── use-uoms.ts
│   │   │   │   │   ├── api/
│   │   │   │   │   │   ├── customers.api.ts
│   │   │   │   │   │   └── suppliers.api.ts
│   │   │   │   │   ├── types/
│   │   │   │   │   │   ├── customer.types.ts
│   │   │   │   │   │   └── supplier.types.ts
│   │   │   │   │   └── schemas/
│   │   │   │   │       └── customer.schema.ts
│   │   │   │   │
│   │   │   │   └── auth/
│   │   │   │       ├── components/
│   │   │   │       │   ├── login-form.tsx
│   │   │   │       │   └── auth-provider.tsx
│   │   │   │       ├── hooks/
│   │   │   │       │   └── use-auth.ts
│   │   │   │       └── api/
│   │   │   │           └── auth.api.ts
│   │   │   │
│   │   │   ├── components/                 # Shared components
│   │   │   │   ├── ui/                     # shadcn/ui components
│   │   │   │   │   ├── button.tsx
│   │   │   │   │   ├── input.tsx
│   │   │   │   │   ├── select.tsx
│   │   │   │   │   ├── table.tsx
│   │   │   │   │   ├── dialog.tsx
│   │   │   │   │   ├── form.tsx
│   │   │   │   │   ├── card.tsx
│   │   │   │   │   └── ... (other shadcn components)
│   │   │   │   │
│   │   │   │   ├── layout/
│   │   │   │   │   ├── sidebar.tsx
│   │   │   │   │   ├── header.tsx
│   │   │   │   │   ├── breadcrumb.tsx
│   │   │   │   │   └── mobile-nav.tsx
│   │   │   │   │
│   │   │   │   ├── common/
│   │   │   │   │   ├── data-table.tsx         # Reusable data table
│   │   │   │   │   ├── pagination.tsx
│   │   │   │   │   ├── search-input.tsx
│   │   │   │   │   ├── date-range-picker.tsx
│   │   │   │   │   ├── loading-spinner.tsx
│   │   │   │   │   ├── error-boundary.tsx
│   │   │   │   │   ├── confirmation-dialog.tsx
│   │   │   │   │   └── toast-provider.tsx
│   │   │   │   │
│   │   │   │   └── charts/
│   │   │   │       ├── line-chart.tsx
│   │   │   │       ├── bar-chart.tsx
│   │   │   │       └── pie-chart.tsx
│   │   │   │
│   │   │   ├── lib/                        # Utilities & configurations
│   │   │   │   ├── api/
│   │   │   │   │   ├── client.ts           # Axios/Fetch client
│   │   │   │   │   ├── query-client.ts     # React Query config
│   │   │   │   │   └── error-handler.ts
│   │   │   │   │
│   │   │   │   ├── utils/
│   │   │   │   │   ├── cn.ts               # className utility
│   │   │   │   │   ├── format.ts           # Date, number formatters
│   │   │   │   │   ├── validation.ts       # Custom validators
│   │   │   │   │   └── constants.ts
│   │   │   │   │
│   │   │   │   ├── store/                  # Zustand stores
│   │   │   │   │   ├── auth-store.ts
│   │   │   │   │   ├── ui-store.ts
│   │   │   │   │   └── settings-store.ts
│   │   │   │   │
│   │   │   │   └── i18n/
│   │   │   │       ├── config.ts           # next-intl config
│   │   │   │       ├── messages/
│   │   │   │       │   ├── en.json
│   │   │   │       │   └── th.json
│   │   │   │       └── middleware.ts
│   │   │   │
│   │   │   ├── hooks/                      # Global hooks
│   │   │   │   ├── use-debounce.ts
│   │   │   │   ├── use-local-storage.ts
│   │   │   │   └── use-media-query.ts
│   │   │   │
│   │   │   └── types/                      # Global types
│   │   │       ├── api.types.ts
│   │   │       ├── common.types.ts
│   │   │       └── env.d.ts
│   │   │
│   │   ├── public/
│   │   │   ├── images/
│   │   │   └── fonts/
│   │   │
│   │   ├── .env.local
│   │   ├── .env.example
│   │   ├── next.config.js
│   │   ├── tailwind.config.ts
│   │   ├── tsconfig.json
│   │   ├── package.json
│   │   └── README.md
│   │
│   └── frontoffice/                        # Front Office App (similar structure)
│       └── src/
│           └── ... (similar to backoffice but simplified)
│
├── packages/                               # Shared packages (if monorepo)
│   ├── ui/                                 # Shared UI components
│   │   ├── src/
│   │   │   └── components/
│   │   └── package.json
│   │
│   ├── types/                              # Shared TypeScript types
│   │   ├── src/
│   │   │   └── index.ts
│   │   └── package.json
│   │
│   └── utils/                              # Shared utilities
│       ├── src/
│       │   └── index.ts
│       └── package.json
│
├── package.json                            # Root package.json (workspace)
├── turbo.json                              # Turbo config (if using Turborepo)
└── pnpm-workspace.yaml                     # pnpm workspace config
```

---

### Key Architectural Patterns

#### 1. App Router (Next.js 14+)

**File-based Routing**:
```
app/
├── (auth)/                    # Route group (no URL segment)
│   ├── login/page.tsx        # /login
│   └── layout.tsx            # Auth layout
│
├── (dashboard)/              # Route group
│   ├── orders/
│   │   ├── page.tsx          # /orders
│   │   └── [id]/
│   │       └── page.tsx      # /orders/123
│   └── layout.tsx            # Dashboard layout
```

**Server Components by Default**:
```tsx
// app/orders/page.tsx (Server Component)
import { getOrders } from '@/features/orders/api/customer-orders.api'

export default async function OrdersPage() {
  const orders = await getOrders() // Direct API call on server

  return <OrderList orders={orders} />
}
```

**Client Components When Needed**:
```tsx
'use client' // Mark as client component

import { useState } from 'react'

export function OrderForm() {
  const [data, setData] = useState({})
  // Interactive features, hooks, event handlers
}
```

---

#### 2. Feature-Based Structure

Each feature is self-contained with:
- **components/** - UI components
- **hooks/** - React Query hooks, custom hooks
- **api/** - API client functions
- **types/** - TypeScript types
- **schemas/** - Zod validation schemas

**Example: Customer Orders Feature**

```tsx
// features/orders/api/customer-orders.api.ts
import { apiClient } from '@/lib/api/client'
import type { CustomerOrder, CreateOrderRequest } from '../types/customer-order.types'

export const customerOrdersApi = {
  getAll: () => apiClient.get<CustomerOrder[]>('/api/orders/customer'),
  getById: (id: string) => apiClient.get<CustomerOrder>(`/api/orders/customer/${id}`),
  create: (data: CreateOrderRequest) => apiClient.post('/api/orders/customer', data),
  update: (id: string, data: Partial<CustomerOrder>) =>
    apiClient.put(`/api/orders/customer/${id}`, data),
  delete: (id: string) => apiClient.delete(`/api/orders/customer/${id}`)
}

// features/orders/hooks/use-customer-orders.ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { customerOrdersApi } from '../api/customer-orders.api'

export function useCustomerOrders() {
  return useQuery({
    queryKey: ['customer-orders'],
    queryFn: customerOrdersApi.getAll
  })
}

export function useCreateCustomerOrder() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: customerOrdersApi.create,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customer-orders'] })
    }
  })
}

// features/orders/components/customer-order-form.tsx
'use client'

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { customerOrderSchema } from '../schemas/customer-order.schema'
import { useCreateCustomerOrder } from '../hooks/use-customer-orders'

export function CustomerOrderForm() {
  const { mutate, isPending } = useCreateCustomerOrder()

  const form = useForm({
    resolver: zodResolver(customerOrderSchema)
  })

  const onSubmit = (data) => {
    mutate(data)
  }

  return <form onSubmit={form.handleSubmit(onSubmit)}>...</form>
}

// features/orders/schemas/customer-order.schema.ts
import { z } from 'zod'

export const customerOrderSchema = z.object({
  customerId: z.string().min(1, 'Customer is required'),
  orderDate: z.date(),
  deliveryRound: z.enum(['1', '2', '3']),
  lines: z.array(z.object({
    productId: z.string(),
    quantity: z.number().positive(),
    uomId: z.string()
  }))
})
```

---

#### 3. Type-Safe API Integration

**API Client Setup**:
```tsx
// lib/api/client.ts
import axios from 'axios'

export const apiClient = axios.create({
  baseURL: process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5101',
  headers: {
    'Content-Type': 'application/json'
  }
})

// Request interceptor
apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem('token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// Response interceptor
apiClient.interceptors.response.use(
  (response) => response.data,
  (error) => {
    // Global error handling
    if (error.response?.status === 401) {
      // Redirect to login
    }
    return Promise.reject(error)
  }
)
```

**Type-Safe API Calls**:
```tsx
// types/api.types.ts
export interface ApiResponse<T> {
  success: boolean
  data: T
  message?: string
}

export interface PaginatedResponse<T> {
  items: T[]
  pageNumber: number
  pageSize: number
  totalPages: number
  totalCount: number
}

// Usage
const response = await apiClient.get<ApiResponse<CustomerOrder[]>>('/api/orders')
```

---

#### 4. React Query for Server State

**Query Client Setup**:
```tsx
// lib/api/query-client.ts
import { QueryClient } from '@tanstack/react-query'

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 60 * 1000, // 1 minute
      retry: 3,
      refetchOnWindowFocus: false
    }
  }
})

// app/layout.tsx
import { QueryClientProvider } from '@tanstack/react-query'
import { queryClient } from '@/lib/api/query-client'

export default function RootLayout({ children }) {
  return (
    <QueryClientProvider client={queryClient}>
      {children}
    </QueryClientProvider>
  )
}
```

**Usage in Components**:
```tsx
// Queries
const { data, isLoading, error } = useQuery({
  queryKey: ['products'],
  queryFn: () => productsApi.getAll()
})

// Mutations
const { mutate, isPending } = useMutation({
  mutationFn: productsApi.create,
  onSuccess: () => {
    queryClient.invalidateQueries({ queryKey: ['products'] })
    toast.success('Product created')
  }
})

// Pagination
const { data, isLoading } = useQuery({
  queryKey: ['products', page, pageSize],
  queryFn: () => productsApi.getAll({ page, pageSize })
})
```

---

#### 5. Form Handling with React Hook Form + Zod

**Form Schema**:
```tsx
// features/inventory/schemas/product.schema.ts
import { z } from 'zod'

export const productSchema = z.object({
  name: z.string().min(1, 'Name is required').max(256),
  description: z.string().optional(),
  uomId: z.string().min(1, 'UOM is required'),
  basePrice: z.number().positive('Price must be positive'),
  isActive: z.boolean().default(true)
})

export type ProductFormData = z.infer<typeof productSchema>
```

**Form Component**:
```tsx
'use client'

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { productSchema, type ProductFormData } from '../schemas/product.schema'
import { Form, FormField, FormItem, FormLabel, FormControl, FormMessage } from '@/components/ui/form'
import { Input } from '@/components/ui/input'
import { Button } from '@/components/ui/button'

export function ProductForm({ initialData }: { initialData?: ProductFormData }) {
  const form = useForm<ProductFormData>({
    resolver: zodResolver(productSchema),
    defaultValues: initialData || {
      name: '',
      description: '',
      basePrice: 0,
      isActive: true
    }
  })

  const onSubmit = (data: ProductFormData) => {
    // Handle submit
  }

  return (
    <Form {...form}>
      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4">
        <FormField
          control={form.control}
          name="name"
          render={({ field }) => (
            <FormItem>
              <FormLabel>Product Name</FormLabel>
              <FormControl>
                <Input {...field} />
              </FormControl>
              <FormMessage />
            </FormItem>
          )}
        />

        {/* Other fields... */}

        <Button type="submit">Submit</Button>
      </form>
    </Form>
  )
}
```

---

#### 6. Data Tables with TanStack Table

**Reusable Data Table Component**:
```tsx
// components/common/data-table.tsx
'use client'

import {
  ColumnDef,
  flexRender,
  getCoreRowModel,
  getPaginationRowModel,
  getSortedRowModel,
  useReactTable
} from '@tanstack/react-table'

import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from '@/components/ui/table'

interface DataTableProps<TData, TValue> {
  columns: ColumnDef<TData, TValue>[]
  data: TData[]
}

export function DataTable<TData, TValue>({
  columns,
  data
}: DataTableProps<TData, TValue>) {
  const table = useReactTable({
    data,
    columns,
    getCoreRowModel: getCoreRowModel(),
    getPaginationRowModel: getPaginationRowModel(),
    getSortedRowModel: getSortedRowModel()
  })

  return (
    <div>
      <Table>
        <TableHeader>
          {table.getHeaderGroups().map((headerGroup) => (
            <TableRow key={headerGroup.id}>
              {headerGroup.headers.map((header) => (
                <TableHead key={header.id}>
                  {flexRender(header.column.columnDef.header, header.getContext())}
                </TableHead>
              ))}
            </TableRow>
          ))}
        </TableHeader>
        <TableBody>
          {table.getRowModel().rows.map((row) => (
            <TableRow key={row.id}>
              {row.getVisibleCells().map((cell) => (
                <TableCell key={cell.id}>
                  {flexRender(cell.column.columnDef.cell, cell.getContext())}
                </TableCell>
              ))}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  )
}
```

**Usage**:
```tsx
// features/orders/components/customer-order-list.tsx
'use client'

import { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@/components/common/data-table'
import { CustomerOrder } from '../types/customer-order.types'

const columns: ColumnDef<CustomerOrder>[] = [
  {
    accessorKey: 'id',
    header: 'Order ID'
  },
  {
    accessorKey: 'customerName',
    header: 'Customer'
  },
  {
    accessorKey: 'orderDate',
    header: 'Order Date',
    cell: ({ row }) => new Date(row.getValue('orderDate')).toLocaleDateString()
  },
  {
    accessorKey: 'totalAmount',
    header: 'Total',
    cell: ({ row }) => `฿${row.getValue<number>('totalAmount').toFixed(2)}`
  }
]

export function CustomerOrderList({ data }: { data: CustomerOrder[] }) {
  return <DataTable columns={columns} data={data} />
}
```

---

#### 7. Internationalization (i18n)

**next-intl Configuration**:
```tsx
// lib/i18n/config.ts
import { getRequestConfig } from 'next-intl/server'

export default getRequestConfig(async ({ locale }) => ({
  messages: (await import(`./messages/${locale}.json`)).default
}))

// middleware.ts
import createMiddleware from 'next-intl/middleware'

export default createMiddleware({
  locales: ['en', 'th'],
  defaultLocale: 'en'
})

export const config = {
  matcher: ['/((?!api|_next|.*\\..*).*)']
}
```

**Message Files**:
```json
// lib/i18n/messages/en.json
{
  "orders": {
    "title": "Customer Orders",
    "create": "Create Order",
    "edit": "Edit Order",
    "delete": "Delete Order"
  },
  "products": {
    "title": "Products",
    "name": "Product Name",
    "price": "Price"
  }
}

// lib/i18n/messages/th.json
{
  "orders": {
    "title": "คำสั่งซื้อลูกค้า",
    "create": "สร้างคำสั่งซื้อ",
    "edit": "แก้ไขคำสั่งซื้อ",
    "delete": "ลบคำสั่งซื้อ"
  },
  "products": {
    "title": "สินค้า",
    "name": "ชื่อสินค้า",
    "price": "ราคา"
  }
}
```

**Usage in Components**:
```tsx
import { useTranslations } from 'next-intl'

export function OrdersPage() {
  const t = useTranslations('orders')

  return (
    <div>
      <h1>{t('title')}</h1>
      <Button>{t('create')}</Button>
    </div>
  )
}
```

---

#### 8. Report Matrix Component

**Order Matrix Report** (Product × Customer):
```tsx
// features/reports/components/order-matrix-report.tsx
'use client'

import { useOrderMatrix } from '../hooks/use-order-matrix'
import { Button } from '@/components/ui/button'
import { Download } from 'lucide-react'

export function OrderMatrixReport() {
  const { data, isLoading } = useOrderMatrix()
  const { exportToExcel, exportToPDF } = useExportReport()

  if (isLoading) return <div>Loading...</div>

  return (
    <div>
      <div className="mb-4 flex gap-2">
        <Button onClick={() => exportToExcel(data)}>
          <Download className="mr-2 h-4 w-4" />
          Export Excel
        </Button>
        <Button onClick={() => exportToPDF(data)}>
          <Download className="mr-2 h-4 w-4" />
          Export PDF
        </Button>
      </div>

      <table className="w-full border-collapse">
        <thead>
          <tr>
            <th className="border p-2">Product</th>
            {data.customers.map(customer => (
              <th key={customer.id} className="border p-2">
                {customer.abbreviation}
              </th>
            ))}
            <th className="border p-2">Total</th>
          </tr>
        </thead>
        <tbody>
          {data.products.map(product => (
            <tr key={product.id}>
              <td className="border p-2">{product.name}</td>
              {data.customers.map(customer => {
                const quantity = data.matrix[product.id]?.[customer.id] || 0
                return (
                  <td key={customer.id} className="border p-2 text-right">
                    {quantity}
                  </td>
                )
              })}
              <td className="border p-2 text-right font-bold">
                {data.productTotals[product.id]}
              </td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr>
            <td className="border p-2 font-bold">Total</td>
            {data.customers.map(customer => (
              <td key={customer.id} className="border p-2 text-right font-bold">
                {data.customerTotals[customer.id]}
              </td>
            ))}
            <td className="border p-2 text-right font-bold">
              {data.grandTotal}
            </td>
          </tr>
        </tfoot>
      </table>
    </div>
  )
}
```

---

### Development Workflow

#### 1. Environment Variables

```bash
# .env.local
NEXT_PUBLIC_API_URL=http://localhost:5101
NEXT_PUBLIC_APP_NAME=ProcureFresh
NEXT_PUBLIC_DEFAULT_LOCALE=th
```

#### 2. Scripts

```json
// package.json
{
  "scripts": {
    "dev": "next dev",
    "build": "next build",
    "start": "next start",
    "lint": "next lint",
    "type-check": "tsc --noEmit",
    "format": "prettier --write ."
  }
}
```

#### 3. Development Commands

```bash
# Install dependencies
pnpm install

# Run development server (port 3000)
pnpm dev

# Type checking
pnpm type-check

# Linting
pnpm lint

# Build for production
pnpm build

# Start production server
pnpm start
```

---

### Summary: Frontend Architecture Benefits

| Benefit | How It's Achieved |
|---------|-------------------|
| **Type Safety** | TypeScript + Zod schemas, typed API client |
| **Developer Experience** | Next.js App Router, hot reload, TypeScript autocomplete |
| **Performance** | Server Components, automatic code splitting, image optimization |
| **Maintainability** | Feature-based structure, separation of concerns |
| **Scalability** | Monorepo structure, shared packages |
| **Data Management** | React Query for caching, Zustand for client state |
| **Form Handling** | React Hook Form + Zod validation |
| **UI Consistency** | shadcn/ui components, Tailwind CSS |
| **Internationalization** | next-intl for Thai/English support |
| **Business Flow Support** | Feature modules align with business processes |

---

## Database Insert Patterns

### Critical Pattern: Entity Framework Insert Operations

**Database Insert Operations**:
- **NEVER manually set Primary Key values** - PKs are automatically generated by database triggers
- **Only specify required columns** - Do not include columns with default values or auto-generated fields in INSERT statements
- **Trigger-managed fields**: Primary keys (`id`), timestamps (`created_at`, `updated_at`), audit fields are handled by database
- **Entity Framework**: When using EF Core, only set properties that have explicit user-provided values

**Example Pattern**:
```csharp
// ❌ WRONG - Don't set PK or auto-generated fields
var product = new Product {
    Id = "PROD-001",           // Never set this
    Name = "Widget",
    CreatedAt = DateTime.Now   // Never set this
};

// ✅ CORRECT - Only set user-provided values
var product = new Product {
    Name = "Widget",
    Description = "A useful widget",
    UomId = selectedUomId
    // PK and timestamps handled by database
};
```

---

## PostgreSQL-Specific Features

### Entity Framework Configuration Examples

```csharp
// Composite primary key configuration
modelBuilder.Entity<KeyGenerated>()
    .HasKey(kg => new { kg.KeyTable, kg.KeyPrefix });

// PostgreSQL array type configuration
modelBuilder.Entity<KeyConfigChild>()
    .Property(e => e.AllowedStatuses)
    .HasColumnType("text[]");

// Enum to string conversion
modelBuilder.Entity<StockMove>()
    .Property(e => e.MoveType)
    .HasConversion<string>();
```

---

## Mobile Operation Mode Data Flows

### Create Operation Example (Product Creation)

**HYBRID MODE:**
```
1. Save to local database (status: pending)
2. If online → Send to server → Update status: synced
3. If offline → Add to sync queue → Show offline badge
4. When reconnect → Auto sync from queue
```

**ONLINE ONLY:**
```
1. Check connection → If no connection, BLOCK operation
2. Send to server (server generates ID)
3. Cache locally for performance
4. Show success
```

**OFFLINE ONLY:**
```
1. Save to local database only (status: offline_only)
2. Generate local UUID
3. Show success (never syncs)
```

### Read Operation Example (Fetch Products)

**HYBRID MODE:**
```
1. If online → Fetch from server → Update local cache
2. If offline → Fetch from local cache
3. Always returns data (online or offline)
```

**ONLINE ONLY:**
```
1. Must fetch from server (cache for speed)
2. If offline → Show error, no data returned
```

**OFFLINE ONLY:**
```
1. Always fetch from local database
2. Never contacts server
```

---

## Sync Queue System Flow

### What Gets Queued (Hybrid Mode Only)
- Create operations (new records)
- Update operations (modified records)
- Delete operations (soft deletes)

### Queue Processing Flow
```
1. Automatic sync when connection restored
2. Manual sync via sync button
3. Background sync (periodic, when app in background)
4. Batch processing for efficiency
```

### Conflict Resolution Flow
When local and server data conflict:
```
1. Detect conflict (version mismatch)
2. Show conflict dialog to user
3. Options:
   - Server Wins: Discard local changes
   - Local Wins: Force update server
   - Newer Wins: Compare timestamps
   - Manual Merge: Let user decide per field
```

---

## Sync Status Indicators

Visual feedback for sync status:
- ✅ **Synced**: Data is up-to-date with server
- 🔄 **Pending**: Waiting to sync (offline badge shown)
- ⚠️ **Conflict**: Requires user intervention
- ❌ **Failed**: Sync error (will retry)
- 📴 **Offline Only**: Never syncs (no indicator needed)

---

## Mode Switching Flow

### Validation Before Switch
```
1. Check mode requirements (e.g., internet for Online Only)
2. Warn about pending sync items
3. Verify local database ready
```

### Switch Process
```
1. Validate new mode requirements
2. Optional: Sync pending items first
3. Optional: Request password
4. Show confirmation dialog
5. Apply mode change
6. Update UI indicators
7. Log mode change to server
```

### Restrictions
- Admin can lock mode (prevent user changes)
- Password can be required for changes
- Server can override local mode setting

---

## Responsive Design Code Patterns

### Mandatory Overflow Prevention Rules

**CRITICAL**: All UI components MUST prevent overflow and be fully responsive across all screen sizes.

1. **Dialogs**: MUST wrap content Column with SingleChildScrollView
2. **Lists**: Use ListView.builder for dynamic lists, never Column with many children
3. **Text**: ALWAYS set `maxLines` and `overflow: TextOverflow.ellipsis` for variable-length text
4. **Rows**: Use Flexible/Expanded for dynamic width children, avoid hard-coded widths
5. **Testing**: Test all UI at various screen sizes (narrow phones, tablets, wide screens)

### Flutter Widget Patterns

```dart
// ✅ CORRECT - Dialog with scrollable content
showDialog(
  context: context,
  builder: (context) => AlertDialog(
    title: Text('Title'),
    content: SingleChildScrollView(  // MUST wrap Column
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          // Content here
        ],
      ),
    ),
  ),
);

// ✅ CORRECT - Text with overflow handling
Text(
  longText,
  maxLines: 2,
  overflow: TextOverflow.ellipsis,
);

// ✅ CORRECT - Responsive row
Row(
  children: [
    Flexible(
      child: Text(dynamicText, overflow: TextOverflow.ellipsis),
    ),
    SizedBox(width: 8),
    Icon(Icons.check),
  ],
);

// ✅ CORRECT - Layout-aware sizing
LayoutBuilder(
  builder: (context, constraints) {
    final isNarrow = constraints.maxWidth < 200;
    return Container(
      padding: EdgeInsets.all(isNarrow ? 8 : 16),
      child: // ...
    );
  },
);
```

---

## Theme Color Palettes

### GOJO Theme (Default) - Icon: 🌸
```dart
Primary: #6A4C93        // Deeper Lavender Purple
Secondary: #8A6EAB      // Medium Lavender
Tertiary: #B39DDB       // Light Lavender
AppBar: #7B68A8         // Deeper Medium Lavender
Button: #8A6EAB         // Richer Lavender
Background: #F0E8F5     // Richer Lavender Background
Text: #3D2C5F           // Deeper Purple Text
Gradient Start: #7B68A8
Gradient Middle: #6A4C93
Gradient End: #4A148C
Preview Color: #6A4C93  // Used in ThemeSelector
```

### Natural Fresh Theme - Icon: 🌿
```dart
Primary: #2E7D32        // Deep Forest Green
Secondary: #66BB6A      // Light Green
Tertiary: #81C784       // Soft Green
AppBar: #388E3C         // Fresh Green
Button: #4CAF50         // Natural Green
Background: #F1F8E9     // Light Green Background
Text: #1B5E20           // Dark Green Text
Gradient Start: #388E3C
Gradient Middle: #2E7D32
Gradient End: #1B5E20
Preview Color: #2E7D32  // Used in ThemeSelector
```

### Earth Tone Theme - Icon: 🌍
```dart
Primary: #5D4037        // Deep Brown
Secondary: #A1887F      // Light Brown
Tertiary: #BCAAA4       // Soft Brown
AppBar: #6D4C41         // Medium Brown
Button: #8D6E63         // Light Brown
Background: #FFF8E1     // Light Amber Background
Text: #3E2723           // Dark Brown Text
Gradient Start: #6D4C41
Gradient Middle: #5D4037
Gradient End: #3E2723
Preview Color: #5D4037  // Used in ThemeSelector
```

### Ocean Blue Theme - Icon: 🌊
```dart
Primary: #0277BD        // Deep Ocean Blue
Secondary: #29B6F6      // Light Ocean Blue
Tertiary: #81D4FA       // Soft Ocean Blue
AppBar: #0288D1         // Medium Ocean Blue
Button: #039BE5         // Bright Ocean Blue
Background: #E3F2FD     // Light Ocean Background
Text: #01579B           // Dark Ocean Blue Text
Gradient Start: #0288D1
Gradient Middle: #0277BD
Gradient End: #01579B
Preview Color: #0277BD  // Used in ThemeSelector
```

---

## Backend Logging Examples

### Logging Tables (PostgreSQL)

**IMPORTANT**:
- Use `TIMESTAMPTZ` for all timestamp columns to properly handle timezone conversions and store data in UTC
- Primary keys do NOT have DEFAULT values - they are generated by database triggers (same as other tables)

#### 1. action_logs - User Actions & Operations
```sql
CREATE TABLE action_logs (
    id VARCHAR(64) PRIMARY KEY,  -- Generated by trigger
    user_id VARCHAR(64) NOT NULL REFERENCES users(id),
    session_id VARCHAR(64),
    action_type VARCHAR(32) NOT NULL,
    entity_type VARCHAR(64) NOT NULL,
    entity_id VARCHAR(64),
    screen_name VARCHAR(128),
    feature_name VARCHAR(128),
    action_description TEXT,
    old_values JSONB,
    new_values JSONB,
    changed_fields TEXT[],
    ip_address INET,
    user_agent TEXT,
    app_version VARCHAR(32),
    platform VARCHAR(32),
    device_info JSONB,
    status VARCHAR(32) DEFAULT 'success',
    error_message TEXT,
    duration_ms INTEGER,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_action_logs_user ON action_logs(user_id, created_at DESC);
CREATE INDEX idx_action_logs_entity ON action_logs(entity_type, entity_id);
CREATE INDEX idx_action_logs_created ON action_logs(created_at DESC);
```

#### 2. api_logs - API Request/Response Logs
```sql
CREATE TABLE api_logs (
    id VARCHAR(64) PRIMARY KEY,  -- Generated by trigger
    user_id VARCHAR(64) REFERENCES users(id),
    session_id VARCHAR(64),
    method VARCHAR(16) NOT NULL,
    endpoint VARCHAR(512) NOT NULL,
    query_string TEXT,
    status_code INTEGER,
    response_size_bytes INTEGER,
    duration_ms INTEGER,
    ip_address INET,
    user_agent TEXT,
    connection_type VARCHAR(32),
    is_success BOOLEAN DEFAULT FALSE,
    error_type VARCHAR(64),
    error_message TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_api_logs_endpoint ON api_logs(endpoint, created_at DESC);
CREATE INDEX idx_api_logs_created ON api_logs(created_at DESC);
```

#### 3. error_logs - Errors & Exceptions
```sql
CREATE TABLE error_logs (
    id VARCHAR(64) PRIMARY KEY,  -- Generated by trigger
    user_id VARCHAR(64) REFERENCES users(id),
    session_id VARCHAR(64),
    error_type VARCHAR(64) NOT NULL,
    error_message TEXT NOT NULL,
    stack_trace TEXT,
    error_source VARCHAR(256),
    screen_name VARCHAR(128),
    feature_name VARCHAR(128),
    action_being_performed TEXT,
    app_version VARCHAR(32),
    platform VARCHAR(32),
    device_info JSONB,
    severity VARCHAR(32) DEFAULT 'error',
    is_fatal BOOLEAN DEFAULT FALSE,
    is_resolved BOOLEAN DEFAULT FALSE,
    resolved_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_error_logs_severity ON error_logs(severity, created_at DESC);
CREATE INDEX idx_error_logs_created ON error_logs(created_at DESC);
```

#### 4. sync_logs - Synchronization Operations
```sql
CREATE TABLE sync_logs (
    id VARCHAR(64) PRIMARY KEY,  -- Generated by trigger
    user_id VARCHAR(64) REFERENCES users(id),
    session_id VARCHAR(64),
    sync_type VARCHAR(32) NOT NULL,
    entity_type VARCHAR(64),
    total_items INTEGER DEFAULT 0,
    synced_items INTEGER DEFAULT 0,
    failed_items INTEGER DEFAULT 0,
    conflict_items INTEGER DEFAULT 0,
    status VARCHAR(32) DEFAULT 'pending',
    started_at TIMESTAMPTZ NOT NULL,
    completed_at TIMESTAMPTZ,
    duration_ms INTEGER,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_sync_logs_user ON sync_logs(user_id, created_at DESC);
CREATE INDEX idx_sync_logs_created ON sync_logs(created_at DESC);
```

#### 5. session_logs - User Sessions
```sql
CREATE TABLE session_logs (
    id VARCHAR(64) PRIMARY KEY,  -- Session ID from mobile (not generated by trigger)
    user_id VARCHAR(64) REFERENCES users(id),
    started_at TIMESTAMPTZ NOT NULL,
    ended_at TIMESTAMPTZ,
    duration_ms INTEGER,
    device_info JSONB,
    app_version VARCHAR(32),
    platform VARCHAR(32),
    screens_visited INTEGER DEFAULT 0,
    actions_performed INTEGER DEFAULT 0,
    is_active BOOLEAN DEFAULT TRUE,
    end_reason VARCHAR(64),
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_session_logs_user ON session_logs(user_id, started_at DESC);
```

#### 6. user_mode_configs - Operation Mode Configuration
```sql
CREATE TABLE user_mode_configs (
    id VARCHAR(64) PRIMARY KEY,  -- Generated by trigger
    user_id VARCHAR(64) NOT NULL REFERENCES users(id),
    mode VARCHAR(32) NOT NULL DEFAULT 'hybrid',
    allow_mode_change BOOLEAN DEFAULT TRUE,
    sync_on_mode_change BOOLEAN DEFAULT TRUE,
    requires_password_for_change BOOLEAN DEFAULT FALSE,
    configured_by VARCHAR(64),
    configured_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    source VARCHAR(32) DEFAULT 'user',
    previous_mode VARCHAR(32),
    mode_changed_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT unique_user_config UNIQUE(user_id)
);
```

#### 7. mode_change_logs - Mode Change History
```sql
CREATE TABLE mode_change_logs (
    id VARCHAR(64) PRIMARY KEY,  -- Generated by trigger
    user_id VARCHAR(64) NOT NULL REFERENCES users(id),
    old_mode VARCHAR(32) NOT NULL,
    new_mode VARCHAR(32) NOT NULL,
    changed_by VARCHAR(64),
    change_reason TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_mode_change_logs_user ON mode_change_logs(user_id, created_at DESC);
```

### Mobile Logging Implementation Example

```dart
// lib/core/utils/logger.dart
class Logger {
  static Future<void> logAction(String action, String entity) async {
    await apiClient.post('/api/logs/actions', {
      // No 'id' field - backend trigger generates it
      'action_type': action,
      'entity_type': entity,
      'timestamp': DateTime.now().toUtc().toIso8601String(),
    });
  }

  static Future<void> logError(String message, {String? stackTrace}) async {
    await apiClient.post('/api/logs/errors', {
      // No 'id' field - backend trigger generates it
      'error_message': message,
      'stack_trace': stackTrace,
      'timestamp': DateTime.now().toUtc().toIso8601String(),
    });
  }
}
```

---

## Migration Plan & Examples

### Overview
Migrate from current simple structure to Clean Architecture with offline support over **13 weeks** in 8 phases.

### Phase 1: Foundation Setup (Week 1-2)
**Goal**: Set up core infrastructure without breaking existing app

**Tasks:**
1. Create new directory structure
2. Add new dependencies to pubspec.yaml
3. Create backend logging tables
4. Set up local database (SQLite)

**Deliverables:**
- ✅ New folder structure created
- ✅ Dependencies added and tested
- ✅ Backend logging tables deployed
- ✅ SQLite database initialized

### Phase 2: Core Implementation (Week 3-4)
**Goal**: Implement core systems (database, sync, modes)

**Tasks:**
1. Implement local database layer
2. Create operation mode system
3. Build sync engine foundation
4. Create backend logging APIs

**Deliverables:**
- ✅ Local database working
- ✅ Mode switching implemented
- ✅ Sync manager created
- ✅ Logging endpoints deployed

### Phase 3: Data Layer Migration (Week 5-6)
**Goal**: Move existing code to new structure

**Tasks:**
1. Move existing models to data/models
2. Create data sources (local + remote)
3. Implement repositories with mode awareness
4. Keep existing code working in parallel

**Deliverables:**
- ✅ Models migrated
- ✅ Data sources implemented
- ✅ Repositories working in all 3 modes

### Phase 4: Domain Layer (Week 7)
**Goal**: Extract business logic to use cases

**Tasks:**
1. Create domain entities
2. Create use cases for each operation
3. Add sync metadata to entities
4. Implement mode-aware business logic

**Deliverables:**
- ✅ Domain entities created
- ✅ Use cases implemented
- ✅ Business logic separated

### Phase 5: Presentation Layer Migration (Week 8-9)
**Goal**: Update UI to use new architecture

**Tasks:**
1. Update existing providers
2. Create new providers (Mode, Sync, Connectivity)
3. Update screens to use use cases
4. Add offline indicators to UI

**Deliverables:**
- ✅ All providers updated
- ✅ Screens using new architecture
- ✅ UI shows sync status

### Phase 6: Settings & Mode UI (Week 10)
**Goal**: Add mode configuration UI

**Tasks:**
1. Create mode settings screen
2. Implement mode switching UI
3. Add sync management UI
4. Create conflict resolution dialogs

**Deliverables:**
- ✅ Mode settings screen
- ✅ Sync status UI
- ✅ Conflict resolution working

### Phase 7: Testing & Refinement (Week 11-12)
**Goal**: Comprehensive testing

**Tasks:**
1. Test all three modes thoroughly
2. Test sync in various scenarios
3. Test offline functionality
4. Performance testing
5. Bug fixes

**Deliverables:**
- ✅ All modes tested
- ✅ Sync working reliably
- ✅ Performance acceptable
- ✅ Bugs fixed

### Phase 8: Cleanup & Documentation (Week 13)
**Goal**: Remove old code, finalize documentation

**Tasks:**
1. Remove old structure
2. Update documentation
3. Create user guides
4. Final testing

**Deliverables:**
- ✅ Old code removed
- ✅ Documentation complete
- ✅ Ready for production

### Migration Checklist

**Phase 1: Foundation**
- [ ] Create directory structure
- [ ] Add dependencies to pubspec.yaml
- [ ] Run `flutter pub get`
- [ ] Create logging tables in database
- [ ] Test database connection

**Phase 2: Core**
- [ ] Implement SQLite database
- [ ] Create ModeManager
- [ ] Create SyncManager
- [ ] Create backend logging APIs
- [ ] Test core systems

**Phase 3: Data Layer**
- [ ] Move models
- [ ] Create local data sources
- [ ] Create remote data sources
- [ ] Implement repositories
- [ ] Test CRUD operations in all modes

**Phase 4: Domain**
- [ ] Create entities
- [ ] Create use cases
- [ ] Add sync metadata
- [ ] Test business logic

**Phase 5: Presentation**
- [ ] Update providers
- [ ] Create ModeProvider
- [ ] Create SyncProvider
- [ ] Update screens
- [ ] Test UI flow

**Phase 6: Settings**
- [ ] Create mode settings screen
- [ ] Implement mode switching
- [ ] Create sync UI
- [ ] Test mode changes

**Phase 7: Testing**
- [ ] Test Hybrid mode
- [ ] Test Online Only mode
- [ ] Test Offline Only mode
- [ ] Test sync scenarios
- [ ] Fix bugs

**Phase 8: Cleanup**
- [ ] Remove old code
- [ ] Update CLAUDE.md
- [ ] Create user documentation
- [ ] Final production test

### Important Notes

1. **Incremental Migration**: Migrate feature by feature, not all at once
2. **Keep App Working**: Existing functionality must continue working during migration
3. **Test Frequently**: Test after each phase completion
4. **Backend First**: Create backend tables and APIs before mobile implementation
5. **Backwards Compatibility**: Old app versions should continue working
6. **Data Migration**: Plan for migrating existing local data
7. **Rollback Plan**: Have rollback strategy for each phase

### Example: Migrating Products Feature

**Current Structure:**
```
lib/
├── models/
│   └── product.dart
├── services/
│   └── product_service.dart
└── screens/
    └── product_screen.dart
```

**New Structure:**
```
lib/
├── data/
│   ├── datasources/
│   │   ├── local/
│   │   │   └── product_local_datasource.dart
│   │   └── remote/
│   │       └── product_remote_datasource.dart
│   ├── models/
│   │   └── product_model.dart
│   └── repositories/
│       └── product_repository_impl.dart
├── domain/
│   ├── entities/
│   │   └── product.dart
│   ├── repositories/
│   │   └── product_repository.dart
│   └── usecases/
│       └── products/
│           ├── get_products.dart
│           ├── create_product.dart
│           └── sync_products.dart
└── presentation/
    ├── providers/
    │   └── product_provider.dart
    └── screens/
        └── products/
            ├── product_list_screen.dart
            └── product_form_screen.dart
```

**Migration Steps for Products:**
1. Create ProductModel in data/models (with sync metadata)
2. Create local data source (SQLite operations)
3. Create remote data source (API calls)
4. Create repository (mode-aware logic)
5. Create Product entity in domain
6. Create use cases (GetProducts, CreateProduct, etc.)
7. Update ProductProvider to use use cases
8. Update screens to show sync status
9. Test in all three modes
10. Remove old product_service.dart
