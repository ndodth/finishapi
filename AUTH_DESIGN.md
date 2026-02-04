# Authentication & Authorization System Design

Complete guide for implementing secure authentication, role-based authorization, and audit trail system for ProcureFresh.

---

## Table of Contents

1. [System Overview](#system-overview)
2. [Database Schema Design](#database-schema-design)
3. [Authentication Flow](#authentication-flow)
4. [Authorization Model](#authorization-model)
5. [Audit Trail System](#audit-trail-system)
6. [Implementation Guide](#implementation-guide)
7. [Security Best Practices](#security-best-practices)

---

## System Overview

### Features

#### 🔐 Authentication
- User registration with email verification
- Secure login with JWT tokens
- Logout with token revocation
- Password reset functionality
- Refresh token rotation
- Multi-device session management

#### 🛡️ Authorization
- **Role-Based Access Control (RBAC)**: Users assigned to roles (Admin, Manager, User, etc.)
- **Permission-Based Access Control (PBAC)**: Granular permissions for each resource
- **Resource-Level Permissions**: Control CRUD operations per table/feature
- **Dynamic Permission Checking**: Runtime permission validation

#### 📝 Audit Trail
- Track all user operations (Create, Read, Update, Delete)
- Login/Logout history
- Failed login attempts tracking
- Data change history with before/after values
- Session tracking

---

## Database Schema Design

### Core Tables

#### 1. `users` - ผู้ใช้งานในระบบ

```sql
CREATE TABLE users (
    id BIGSERIAL PRIMARY KEY,
    username VARCHAR(64) UNIQUE NOT NULL,
    email VARCHAR(256) UNIQUE NOT NULL,
    password_hash VARCHAR(256) NOT NULL,
    first_name VARCHAR(128),
    last_name VARCHAR(128),
    phone VARCHAR(20),
    is_active BOOLEAN DEFAULT true,
    is_email_verified BOOLEAN DEFAULT false,
    email_verification_token VARCHAR(256),
    email_verification_expires_at TIMESTAMPTZ,
    password_reset_token VARCHAR(256),
    password_reset_expires_at TIMESTAMPTZ,
    last_login_at TIMESTAMPTZ,
    failed_login_attempts INTEGER DEFAULT 0,
    locked_until TIMESTAMPTZ,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    created_by BIGINT REFERENCES users(id),
    updated_by BIGINT REFERENCES users(id)
);

CREATE INDEX idx_users_username ON users(username);
CREATE INDEX idx_users_email ON users(email);
CREATE INDEX idx_users_is_active ON users(is_active);
```

**คอลัมน์สำคัญ:**
- `password_hash`: เก็บ hashed password (BCrypt/PBKDF2)
- `is_active`: สถานะการใช้งาน (ปิดการใช้งานโดยไม่ลบข้อมูล)
- `is_email_verified`: ยืนยัน email แล้วหรือยัง
- `failed_login_attempts`: นับจำนวนครั้งที่ login ไม่สำเร็จ
- `locked_until`: ล็อค account ชั่วคราวเมื่อ login ผิดเกินกำหนด

#### 2. `roles` - บทบาทในระบบ

```sql
CREATE TABLE roles (
    id BIGSERIAL PRIMARY KEY,
    name VARCHAR(64) UNIQUE NOT NULL,
    display_name VARCHAR(128) NOT NULL,
    description TEXT,
    is_system_role BOOLEAN DEFAULT false,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    created_by BIGINT REFERENCES users(id),
    updated_by BIGINT REFERENCES users(id)
);

CREATE INDEX idx_roles_name ON roles(name);
```

**ตัวอย่าง Roles:**
- `SuperAdmin`: สิทธิ์เต็ม ไม่สามารถลบได้
- `Admin`: ผู้ดูแลระบบ
- `Manager`: ผู้จัดการ
- `Purchaser`: เจ้าหน้าที่จัดซื้อ
- `Warehouse`: เจ้าหน้าที่คลังสินค้า
- `Sales`: เจ้าหน้าที่ขาย
- `Viewer`: ดูข้อมูลอย่างเดียว

#### 3. `permissions` - สิทธิ์การเข้าถึง

```sql
CREATE TABLE permissions (
    id BIGSERIAL PRIMARY KEY,
    resource VARCHAR(64) NOT NULL,
    action VARCHAR(32) NOT NULL,
    description TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(resource, action)
);

CREATE INDEX idx_permissions_resource ON permissions(resource);
```

**Permission Format:** `{Resource}.{Action}`

**ตัวอย่าง Permissions:**
```
Product.Create
Product.Read
Product.Update
Product.Delete
Product.Export
Product.Import

Customer.Create
Customer.Read
Customer.Update
Customer.Delete

SalesOrder.Create
SalesOrder.Read
SalesOrder.Update
SalesOrder.Delete
SalesOrder.Approve

PurchaseOrder.Create
PurchaseOrder.Read
PurchaseOrder.Update
PurchaseOrder.Delete
PurchaseOrder.Approve

Warehouse.StockIn
Warehouse.StockOut
Warehouse.StockAdjust
Warehouse.StockTransfer
```

#### 4. `user_roles` - ความสัมพันธ์ User ↔ Role

```sql
CREATE TABLE user_roles (
    user_id BIGINT REFERENCES users(id) ON DELETE CASCADE,
    role_id BIGINT REFERENCES roles(id) ON DELETE CASCADE,
    assigned_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    assigned_by BIGINT REFERENCES users(id),
    PRIMARY KEY (user_id, role_id)
);

CREATE INDEX idx_user_roles_user_id ON user_roles(user_id);
CREATE INDEX idx_user_roles_role_id ON user_roles(role_id);
```

**Note:** User สามารถมีได้หลาย Roles

#### 5. `role_permissions` - ความสัมพันธ์ Role ↔ Permission

```sql
CREATE TABLE role_permissions (
    role_id BIGINT REFERENCES roles(id) ON DELETE CASCADE,
    permission_id BIGINT REFERENCES permissions(id) ON DELETE CASCADE,
    granted_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    granted_by BIGINT REFERENCES users(id),
    PRIMARY KEY (role_id, permission_id)
);

CREATE INDEX idx_role_permissions_role_id ON role_permissions(role_id);
CREATE INDEX idx_role_permissions_permission_id ON role_permissions(permission_id);
```

#### 6. `user_permissions` - สิทธิ์เฉพาะบุคคล (Override)

```sql
CREATE TABLE user_permissions (
    user_id BIGINT REFERENCES users(id) ON DELETE CASCADE,
    permission_id BIGINT REFERENCES permissions(id) ON DELETE CASCADE,
    is_granted BOOLEAN DEFAULT true,
    granted_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    granted_by BIGINT REFERENCES users(id),
    expires_at TIMESTAMPTZ,
    PRIMARY KEY (user_id, permission_id)
);

CREATE INDEX idx_user_permissions_user_id ON user_permissions(user_id);
CREATE INDEX idx_user_permissions_expires_at ON user_permissions(expires_at);
```

**Note:**
- ใช้สำหรับให้สิทธิ์พิเศษหรือเพิกถอนสิทธิ์เฉพาะบุคคล
- `is_granted = true`: ให้สิทธิ์พิเศษ
- `is_granted = false`: เพิกถอนสิทธิ์ (แม้ role จะมีสิทธิ์)
- `expires_at`: สิทธิ์หมดอายุ (NULL = ไม่หมดอายุ)

#### 7. `refresh_tokens` - Token สำหรับ Refresh JWT

```sql
CREATE TABLE refresh_tokens (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT REFERENCES users(id) ON DELETE CASCADE,
    token VARCHAR(512) UNIQUE NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    created_by_ip VARCHAR(45),
    revoked_at TIMESTAMPTZ,
    revoked_by_ip VARCHAR(45),
    replaced_by_token VARCHAR(512),
    device_info TEXT
);

CREATE INDEX idx_refresh_tokens_user_id ON refresh_tokens(user_id);
CREATE INDEX idx_refresh_tokens_token ON refresh_tokens(token);
CREATE INDEX idx_refresh_tokens_expires_at ON refresh_tokens(expires_at);
```

**Token Rotation Strategy:**
- เมื่อใช้ refresh token จะสร้าง token ใหม่และ revoke token เก่า
- เก็บ `replaced_by_token` เพื่อสร้าง token chain
- ตรวจจับการใช้ token ซ้ำ (token reuse detection)

#### 8. `login_history` - ประวัติการเข้าสู่ระบบ

```sql
CREATE TABLE login_history (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT REFERENCES users(id) ON DELETE CASCADE,
    login_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    logout_at TIMESTAMPTZ,
    ip_address VARCHAR(45),
    user_agent TEXT,
    device_info TEXT,
    is_successful BOOLEAN DEFAULT true,
    failure_reason VARCHAR(256),
    session_token VARCHAR(512)
);

CREATE INDEX idx_login_history_user_id ON login_history(user_id);
CREATE INDEX idx_login_history_login_at ON login_history(login_at);
CREATE INDEX idx_login_history_session_token ON login_history(session_token);
```

#### 9. `audit_logs` - บันทึกการทำงานทั้งหมด

```sql
CREATE TABLE audit_logs (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT REFERENCES users(id) ON DELETE SET NULL,
    username VARCHAR(64),
    action VARCHAR(64) NOT NULL,
    resource VARCHAR(64) NOT NULL,
    resource_id VARCHAR(64),
    operation VARCHAR(16) NOT NULL, -- CREATE, READ, UPDATE, DELETE
    old_values JSONB,
    new_values JSONB,
    ip_address VARCHAR(45),
    user_agent TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_audit_logs_user_id ON audit_logs(user_id);
CREATE INDEX idx_audit_logs_resource ON audit_logs(resource);
CREATE INDEX idx_audit_logs_created_at ON audit_logs(created_at);
CREATE INDEX idx_audit_logs_operation ON audit_logs(operation);
```

**ตัวอย่างการบันทึก:**
```json
{
  "user_id": 123,
  "username": "john.doe",
  "action": "Product.Update",
  "resource": "Product",
  "resource_id": "456",
  "operation": "UPDATE",
  "old_values": {
    "name": "Product A",
    "price": 100
  },
  "new_values": {
    "name": "Product A - Updated",
    "price": 120
  },
  "ip_address": "192.168.1.100",
  "created_at": "2025-10-09T10:30:00Z"
}
```

#### 10. `user_sessions` - Session Management

```sql
CREATE TABLE user_sessions (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT REFERENCES users(id) ON DELETE CASCADE,
    session_token VARCHAR(512) UNIQUE NOT NULL,
    refresh_token_id BIGINT REFERENCES refresh_tokens(id) ON DELETE CASCADE,
    ip_address VARCHAR(45),
    user_agent TEXT,
    device_info TEXT,
    started_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    last_activity_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    expires_at TIMESTAMPTZ NOT NULL,
    is_active BOOLEAN DEFAULT true
);

CREATE INDEX idx_user_sessions_user_id ON user_sessions(user_id);
CREATE INDEX idx_user_sessions_session_token ON user_sessions(session_token);
CREATE INDEX idx_user_sessions_is_active ON user_sessions(is_active);
```

---

## Authentication Flow

### 1. User Registration

**Flow:**
```
Client → POST /api/auth/register
{
  "username": "john.doe",
  "email": "john@example.com",
  "password": "SecurePass123!",
  "firstName": "John",
  "lastName": "Doe"
}

Backend:
1. Validate input data
2. Check if username/email already exists
3. Hash password with BCrypt (cost factor: 12)
4. Create user record with is_email_verified = false
5. Generate email verification token
6. Send verification email
7. Return success (without JWT - must verify email first)

Response:
{
  "success": true,
  "message": "Registration successful. Please check your email to verify your account.",
  "userId": 123
}
```

**Validation Rules:**
- Username: 3-64 characters, alphanumeric + underscore
- Email: Valid email format
- Password:
  - Minimum 8 characters
  - At least 1 uppercase letter
  - At least 1 lowercase letter
  - At least 1 number
  - At least 1 special character

### 2. Email Verification

**Flow:**
```
Client → GET /api/auth/verify-email?token=xxx

Backend:
1. Find user by verification token
2. Check if token is expired (24 hours)
3. Set is_email_verified = true
4. Clear verification token
5. Auto-assign default role (e.g., "User")
6. Return success

Response:
{
  "success": true,
  "message": "Email verified successfully. You can now login."
}
```

### 3. User Login

**Flow:**
```
Client → POST /api/auth/login
{
  "loginKey": "john.doe",
  "password": "SecurePass123!",
  "deviceInfo": "Mobile - iOS 15"
}

Backend:
1. Find user by loginKey (matches username or email)
2. Check if user is_active = true
3. Check if account is locked (locked_until)
4. Check if email is verified
5. Verify password hash
6. If password incorrect:
   - Increment failed_login_attempts
   - If attempts >= 5, lock account for 15 minutes
   - Log failed attempt in login_history
   - Return error
7. If password correct:
   - Reset failed_login_attempts to 0
   - Update last_login_at
   - Generate JWT access token (expires: 15 minutes)
   - Generate refresh token (expires: 7 days)
   - Create session record
   - Log successful login in login_history
   - Return tokens + user info

Response:
{
  "success": true,
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "b2d1e8f9a3c4d5e6f7a8b9c0d1e2f3a4...",
  "expiresIn": 900,
  "user": {
    "id": 123,
    "username": "john.doe",
    "email": "john@example.com",
    "firstName": "John",
    "lastName": "Doe",
    "roles": ["User", "Purchaser"],
    "permissions": ["Product.Read", "Product.Create", ...]
  }
}
```

**Note:** `loginKey` accepts either username or email, but the UI displays "Username or Email" for better user experience.

**JWT Payload:**
```json
{
  "sub": "123",
  "username": "john.doe",
  "email": "john@example.com",
  "roles": ["User", "Purchaser"],
  "permissions": ["Product.Read", "Product.Create"],
  "iat": 1696838400,
  "exp": 1696839300,
  "sessionId": "session-token-here"
}
```

### 4. Refresh Token

**Flow:**
```
Client → POST /api/auth/refresh
{
  "refreshToken": "b2d1e8f9a3c4d5e6f7a8b9c0d1e2f3a4..."
}

Backend:
1. Find refresh token in database
2. Check if token is expired
3. Check if token is revoked
4. Get user and verify is_active = true
5. Generate new access token
6. Generate new refresh token
7. Revoke old refresh token (set revoked_at, replaced_by_token)
8. Return new tokens

Response:
{
  "accessToken": "new-jwt-token",
  "refreshToken": "new-refresh-token",
  "expiresIn": 900
}
```

**Token Reuse Detection:**
- ถ้ามีการใช้ refresh token ที่ถูก revoke แล้ว → Revoke ทั้ง token chain → Force logout ทุก session

### 5. User Logout

**Flow:**
```
Client → POST /api/auth/logout
Authorization: Bearer <access-token>

Backend:
1. Verify JWT token
2. Get session from token
3. Mark session as inactive
4. Revoke associated refresh token
5. Log logout in login_history
6. Return success

Response:
{
  "success": true,
  "message": "Logged out successfully"
}
```

### 6. Logout All Devices

**Flow:**
```
Client → POST /api/auth/logout-all
Authorization: Bearer <access-token>

Backend:
1. Verify JWT token
2. Get user_id from token
3. Revoke all refresh tokens for user
4. Mark all sessions as inactive
5. Log action in audit_logs
6. Return success
```

---

## Authorization Model

### Permission Check Logic

```
Function: CheckPermission(userId, resource, action)

1. Get user's roles
2. Get role permissions
3. Get user-specific permissions (overrides)
4. Combine permissions:
   - Start with role permissions
   - Apply user permissions:
     - If user_permission.is_granted = true → Add permission
     - If user_permission.is_granted = false → Remove permission
   - Check expiration (user_permissions.expires_at)
5. Return: HasPermission(resource.action)
```

**Example:**

```
User: john.doe
Roles: [Purchaser, Warehouse]

Role Permissions:
Purchaser:
  - Product.Read
  - Product.Create
  - PurchaseOrder.Create
  - PurchaseOrder.Read

Warehouse:
  - Warehouse.StockIn
  - Warehouse.StockOut
  - Product.Read

User Permissions (Overrides):
  - PurchaseOrder.Approve (is_granted=true, expires_at=2025-12-31)
  - PurchaseOrder.Create (is_granted=false, expires_at=NULL)

Final Permissions for john.doe:
  ✅ Product.Read (from both roles)
  ✅ Product.Create (from Purchaser role)
  ❌ PurchaseOrder.Create (revoked by user permission)
  ✅ PurchaseOrder.Read (from Purchaser role)
  ✅ PurchaseOrder.Approve (granted by user permission, until 2025-12-31)
  ✅ Warehouse.StockIn (from Warehouse role)
  ✅ Warehouse.StockOut (from Warehouse role)
```

### Backend Middleware (.NET)

```csharp
// Custom Authorize Attribute
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequirePermissionAttribute : Attribute
{
    public string Resource { get; }
    public string Action { get; }

    public RequirePermissionAttribute(string resource, string action)
    {
        Resource = resource;
        Action = action;
    }
}

// Usage in API
[HttpPost]
[RequirePermission("Product", "Create")]
public async Task<IActionResult> CreateProduct(CreateProductDto dto)
{
    // Implementation
}
```

### Frontend Permission Check (React)

```tsx
// Permission Hook
const usePermission = (resource: string, action: string): boolean => {
  const { user } = useAuth();
  return user?.permissions?.includes(`${resource}.${action}`) ?? false;
};

// Usage in Components
const ProductForm = () => {
  const canCreate = usePermission('Product', 'Create');
  const canUpdate = usePermission('Product', 'Update');

  if (!canCreate && !canUpdate) {
    return <AccessDenied />;
  }

  return (
    <form>
      {/* Form fields */}
      {canCreate && <Button type="submit">Create</Button>}
      {canUpdate && <Button type="submit">Update</Button>}
    </form>
  );
};
```

### Mobile Permission Check (Flutter)

```dart
class PermissionService {
  final User? currentUser;

  bool hasPermission(String resource, String action) {
    if (currentUser == null) return false;
    return currentUser!.permissions.contains('$resource.$action');
  }

  bool hasAnyPermission(List<String> permissions) {
    return permissions.any((p) => currentUser?.permissions.contains(p) ?? false);
  }
}

// Usage in Widgets
Widget build(BuildContext context) {
  final permissionService = Provider.of<PermissionService>(context);

  if (!permissionService.hasPermission('Product', 'Create')) {
    return AccessDeniedWidget();
  }

  return ProductFormWidget();
}
```

---

## Audit Trail System

### What to Log

#### 1. Authentication Events
- Login success/failure
- Logout
- Password change
- Password reset
- Email verification
- Account lockout

#### 2. Authorization Events
- Permission denied attempts
- Role assignment/removal
- Permission grant/revoke

#### 3. Data Operations
- CREATE: เก็บ new_values
- READ: Log การเข้าถึงข้อมูลสำคัญ (optional)
- UPDATE: เก็บ old_values และ new_values
- DELETE: เก็บ old_values

### Automatic Audit Logging

**Backend Interceptor (.NET):**

```csharp
public class AuditLogInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        var context = eventData.Context;
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added ||
                       e.State == EntityState.Modified ||
                       e.State == EntityState.Deleted);

        foreach (var entry in entries)
        {
            var auditLog = new AuditLog
            {
                UserId = GetCurrentUserId(),
                Resource = entry.Entity.GetType().Name,
                ResourceId = GetEntityId(entry.Entity),
                Operation = entry.State.ToString().ToUpper(),
                OldValues = GetOldValues(entry),
                NewValues = GetNewValues(entry),
                CreatedAt = DateTime.UtcNow
            };

            context.AuditLogs.Add(auditLog);
        }

        return base.SavingChanges(eventData, result);
    }
}
```

### Audit Log Queries

**Get user activity:**
```sql
SELECT
    al.created_at,
    u.username,
    al.action,
    al.resource,
    al.operation,
    al.resource_id
FROM audit_logs al
LEFT JOIN users u ON al.user_id = u.id
WHERE al.user_id = 123
ORDER BY al.created_at DESC
LIMIT 100;
```

**Get resource changes:**
```sql
SELECT
    al.created_at,
    u.username,
    al.operation,
    al.old_values,
    al.new_values
FROM audit_logs al
LEFT JOIN users u ON al.user_id = u.id
WHERE al.resource = 'Product'
  AND al.resource_id = '456'
ORDER BY al.created_at DESC;
```

**Failed login attempts:**
```sql
SELECT
    lh.login_at,
    lh.ip_address,
    lh.failure_reason,
    u.username,
    u.email
FROM login_history lh
JOIN users u ON lh.user_id = u.id
WHERE lh.is_successful = false
  AND lh.login_at > NOW() - INTERVAL '24 hours'
ORDER BY lh.login_at DESC;
```

---

## Implementation Guide

### Phase 1: Database Setup

**Step 1:** Create SQL scripts in `dbscript/`:
```
PCF-002-020000_0001-01-ddl-01.sql  # Auth tables (users, roles, permissions)
PCF-002-020000_0001-01-ddl-02.sql  # Audit tables (audit_logs, login_history)
PCF-002-020000_0001-03-fnc-01.sql  # Helper functions
PCF-002-020000_0001-04-trg-01.sql  # Triggers for updated_at
PCF-002-020000_0001-05-dml-01.sql  # Seed data (default roles & permissions)
```

**Step 2:** Create Entity Framework entities in `backend/PCF.Domain/Entities/Auth/`

**Step 3:** Run migrations:
```bash
dotnet ef migrations add AddAuthenticationSystem
dotnet ef database update
```

### Phase 2: Backend Implementation (.NET)

**Project Structure:**
```
PCF.Domain/
  Entities/Auth/
    User.cs
    Role.cs
    Permission.cs
    UserRole.cs
    RolePermission.cs
    RefreshToken.cs
    AuditLog.cs

PCF.Application/
  Auth/
    Commands/
      Register/
        RegisterCommand.cs
        RegisterCommandHandler.cs
      Login/
        LoginCommand.cs
        LoginCommandHandler.cs
      Logout/
        LogoutCommand.cs
    Queries/
      GetUserPermissions/
        GetUserPermissionsQuery.cs
    DTOs/
      LoginDto.cs
      RegisterDto.cs
      AuthResponseDto.cs

PCF.Infrastructure/
  Auth/
    JwtService.cs
    PasswordHasher.cs
    PermissionService.cs
    AuditLogInterceptor.cs

PCF.API/
  Endpoints/
    AuthEndpoints.cs
  Middleware/
    JwtMiddleware.cs
    PermissionMiddleware.cs
```

**Key Services:**

1. **JwtService**: Generate and validate JWT tokens
2. **PasswordHasher**: Hash and verify passwords (BCrypt)
3. **PermissionService**: Check user permissions
4. **AuditLogInterceptor**: Auto-log data changes

### Phase 3: Frontend Implementation (Next.js)

**Project Structure:**
```
frontend/apps/bo/src/
  features/auth/
    components/
      LoginForm.tsx
      RegisterForm.tsx
      PasswordResetForm.tsx
    hooks/
      useAuth.ts
      usePermission.ts
    api/
      authApi.ts
    types/
      auth.types.ts

  contexts/
    AuthContext.tsx

  middleware/
    authMiddleware.ts

  utils/
    tokenStorage.ts
```

**Key Components:**

1. **AuthContext**: Global auth state
2. **useAuth Hook**: Login, logout, refresh token
3. **usePermission Hook**: Check permissions
4. **Protected Route**: Redirect if not authenticated
5. **Permission Guard**: Hide UI elements based on permissions

### Phase 4: Mobile Implementation (Flutter)

**Project Structure:**
```
lib/
  features/auth/
    data/
      datasources/
        auth_local_datasource.dart
        auth_remote_datasource.dart
      models/
        user_model.dart
        auth_response_model.dart
      repositories/
        auth_repository_impl.dart
    domain/
      entities/
        user.dart
      repositories/
        auth_repository.dart
      usecases/
        login_usecase.dart
        logout_usecase.dart
        check_permission_usecase.dart
    presentation/
      providers/
        auth_provider.dart
      screens/
        login_screen.dart
        register_screen.dart
      widgets/
        permission_guard.dart

  core/
    auth/
      token_manager.dart
      secure_storage.dart
```

**Key Services:**

1. **SecureStorage**: Store tokens securely (flutter_secure_storage)
2. **TokenManager**: Handle token refresh automatically
3. **AuthProvider**: Global auth state
4. **PermissionGuard**: Widget that checks permissions

---

## Security Best Practices

### 1. Password Security
- ✅ Use BCrypt or PBKDF2 with cost factor ≥ 12
- ✅ Enforce strong password policy
- ✅ Never log or expose passwords
- ✅ Hash passwords before storing

### 2. JWT Security
- ✅ Use short expiration (15 minutes for access token)
- ✅ Store refresh token in httpOnly cookie (web) or secure storage (mobile)
- ✅ Implement token rotation
- ✅ Use strong secret key (256-bit minimum)
- ✅ Include session ID in token for revocation

### 3. Account Protection
- ✅ Lock account after 5 failed login attempts
- ✅ Implement CAPTCHA after 3 failed attempts
- ✅ Email notification for suspicious activities
- ✅ Force password change periodically (90 days)

### 4. API Security
- ✅ Use HTTPS only
- ✅ Implement rate limiting
- ✅ Validate all inputs
- ✅ Use CORS properly
- ✅ Implement CSRF protection

### 5. Audit & Monitoring
- ✅ Log all authentication events
- ✅ Monitor failed login attempts
- ✅ Alert on suspicious activities
- ✅ Regular audit log review

### 6. Data Protection
- ✅ Never expose sensitive data in logs
- ✅ Encrypt data at rest
- ✅ Use parameterized queries (prevent SQL injection)
- ✅ Implement principle of least privilege

---

## Initial Seed Data

### Default Roles

```sql
INSERT INTO roles (name, display_name, description, is_system_role) VALUES
('SuperAdmin', 'Super Administrator', 'Full system access, cannot be deleted', true),
('Admin', 'Administrator', 'System administrator with most privileges', false),
('Manager', 'Manager', 'Manager with approval permissions', false),
('Purchaser', 'Purchaser', 'Purchase order management', false),
('Warehouse', 'Warehouse Staff', 'Warehouse and inventory management', false),
('Sales', 'Sales Staff', 'Sales order management', false),
('Viewer', 'Viewer', 'Read-only access', false);
```

### Default Permissions

```sql
-- Product permissions
INSERT INTO permissions (resource, action, description) VALUES
('Product', 'Create', 'Create new products'),
('Product', 'Read', 'View product information'),
('Product', 'Update', 'Update product information'),
('Product', 'Delete', 'Delete products'),
('Product', 'Export', 'Export product data'),
('Product', 'Import', 'Import product data');

-- Customer permissions
INSERT INTO permissions (resource, action, description) VALUES
('Customer', 'Create', 'Create new customers'),
('Customer', 'Read', 'View customer information'),
('Customer', 'Update', 'Update customer information'),
('Customer', 'Delete', 'Delete customers');

-- Sales Order permissions
INSERT INTO permissions (resource, action, description) VALUES
('SalesOrder', 'Create', 'Create sales orders'),
('SalesOrder', 'Read', 'View sales orders'),
('SalesOrder', 'Update', 'Update sales orders'),
('SalesOrder', 'Delete', 'Delete sales orders'),
('SalesOrder', 'Approve', 'Approve sales orders');

-- Purchase Order permissions
INSERT INTO permissions (resource, action, description) VALUES
('PurchaseOrder', 'Create', 'Create purchase orders'),
('PurchaseOrder', 'Read', 'View purchase orders'),
('PurchaseOrder', 'Update', 'Update purchase orders'),
('PurchaseOrder', 'Delete', 'Delete purchase orders'),
('PurchaseOrder', 'Approve', 'Approve purchase orders');

-- Warehouse permissions
INSERT INTO permissions (resource, action, description) VALUES
('Warehouse', 'StockIn', 'Receive stock into warehouse'),
('Warehouse', 'StockOut', 'Release stock from warehouse'),
('Warehouse', 'StockAdjust', 'Adjust stock quantities'),
('Warehouse', 'StockTransfer', 'Transfer stock between warehouses');

-- Report permissions
INSERT INTO permissions (resource, action, description) VALUES
('Report', 'View', 'View reports'),
('Report', 'Export', 'Export reports');

-- User management permissions
INSERT INTO permissions (resource, action, description) VALUES
('User', 'Create', 'Create new users'),
('User', 'Read', 'View user information'),
('User', 'Update', 'Update user information'),
('User', 'Delete', 'Delete users'),
('User', 'AssignRole', 'Assign roles to users'),
('User', 'GrantPermission', 'Grant permissions to users');

-- Role management permissions
INSERT INTO permissions (resource, action, description) VALUES
('Role', 'Create', 'Create new roles'),
('Role', 'Read', 'View role information'),
('Role', 'Update', 'Update role information'),
('Role', 'Delete', 'Delete roles'),
('Role', 'AssignPermission', 'Assign permissions to roles');
```

### SuperAdmin Role Permissions

```sql
-- Grant all permissions to SuperAdmin
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'SuperAdmin'),
    id
FROM permissions;
```

### Default SuperAdmin User

```sql
-- Password: Admin@123 (hashed with BCrypt)
INSERT INTO users (username, email, password_hash, first_name, last_name, is_active, is_email_verified)
VALUES
('admin', 'admin@procurefresh.com', '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O', 'System', 'Administrator', true, true);

-- Assign SuperAdmin role
INSERT INTO user_roles (user_id, role_id)
VALUES
((SELECT id FROM users WHERE username = 'admin'),
 (SELECT id FROM roles WHERE name = 'SuperAdmin'));
```

---

## API Endpoints Summary

### Authentication
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login
- `POST /api/auth/logout` - Logout current session
- `POST /api/auth/logout-all` - Logout all sessions
- `POST /api/auth/refresh` - Refresh access token
- `GET /api/auth/verify-email?token=xxx` - Verify email
- `POST /api/auth/forgot-password` - Request password reset
- `POST /api/auth/reset-password` - Reset password
- `POST /api/auth/change-password` - Change password (authenticated)
- `GET /api/auth/me` - Get current user info

### User Management
- `GET /api/users` - List users (Admin)
- `GET /api/users/:id` - Get user details
- `POST /api/users` - Create user (Admin)
- `PUT /api/users/:id` - Update user
- `DELETE /api/users/:id` - Delete user (Admin)
- `GET /api/users/:id/permissions` - Get user permissions
- `POST /api/users/:id/roles` - Assign role to user
- `DELETE /api/users/:id/roles/:roleId` - Remove role from user
- `POST /api/users/:id/permissions` - Grant permission to user
- `DELETE /api/users/:id/permissions/:permissionId` - Revoke permission

### Role Management
- `GET /api/roles` - List roles
- `GET /api/roles/:id` - Get role details
- `POST /api/roles` - Create role (Admin)
- `PUT /api/roles/:id` - Update role
- `DELETE /api/roles/:id` - Delete role (Admin)
- `GET /api/roles/:id/permissions` - Get role permissions
- `POST /api/roles/:id/permissions` - Assign permission to role
- `DELETE /api/roles/:id/permissions/:permissionId` - Remove permission

### Audit & Monitoring
- `GET /api/audit-logs` - List audit logs (Admin)
- `GET /api/audit-logs/user/:userId` - Get user activity
- `GET /api/audit-logs/resource/:resource/:id` - Get resource changes
- `GET /api/login-history` - List login history
- `GET /api/login-history/user/:userId` - Get user login history
- `GET /api/sessions` - List active sessions
- `DELETE /api/sessions/:id` - Revoke session

---

## Testing Checklist

### Authentication Tests
- [ ] Register with valid data
- [ ] Register with duplicate username/email
- [ ] Register with weak password
- [ ] Email verification success
- [ ] Email verification with expired token
- [ ] Login with correct credentials
- [ ] Login with incorrect password
- [ ] Login with non-existent user
- [ ] Login with unverified email
- [ ] Account lockout after 5 failed attempts
- [ ] Refresh token successfully
- [ ] Refresh token with expired token
- [ ] Refresh token with revoked token
- [ ] Logout successfully
- [ ] Logout all devices

### Authorization Tests
- [ ] Access endpoint with valid permission
- [ ] Access endpoint without permission (403)
- [ ] Access endpoint without authentication (401)
- [ ] User permission override role permission
- [ ] Permission expiration check
- [ ] Multiple roles combine permissions correctly

### Audit Tests
- [ ] CREATE operation logged
- [ ] UPDATE operation logged with old/new values
- [ ] DELETE operation logged with old values
- [ ] Login success logged
- [ ] Login failure logged
- [ ] Permission denied logged

---

## Next Steps

1. **Phase 1:** Create database schema and seed data
2. **Phase 2:** Implement backend authentication (JWT, register, login)
3. **Phase 3:** Implement backend authorization (permission checks)
4. **Phase 4:** Implement audit logging system
5. **Phase 5:** Create frontend authentication UI
6. **Phase 6:** Implement mobile authentication
7. **Phase 7:** Add advanced features (2FA, biometric, SSO)
8. **Phase 8:** Security audit and penetration testing

---

**Document Version:** 1.0
**Last Updated:** 2025-10-09
**Author:** ProcureFresh Development Team
