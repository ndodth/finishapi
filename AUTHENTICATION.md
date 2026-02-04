# Authentication & Authorization

This document provides comprehensive details on ProcureFresh's authentication and authorization system.

## Table of Contents
- [Overview](#overview)
- [Architecture](#architecture)
- [Auth API Endpoints](#auth-api-endpoints)
- [CQRS Pattern Implementation](#cqrs-pattern-implementation)
- [Auth Services](#auth-services)
- [Database Schema](#database-schema)
- [Security Features](#security-features)
- [Frontend Integration](#frontend-integration)
- [Mobile Integration](#mobile-integration)
- [Implementation Examples](#implementation-examples)
- [Best Practices](#best-practices)

## Overview

ProcureFresh implements a comprehensive JWT-based authentication and authorization system with CQRS pattern, supporting:

- **JWT Authentication**: Secure token-based authentication with access and refresh tokens
- **Role-Based Access Control (RBAC)**: Users can have multiple roles with cascading permissions
- **Permission-Based Authorization**: Fine-grained permissions per resource and action
- **User-Level Permissions**: Direct permissions can be granted to individual users
- **Session Management**: Track and manage active user sessions across devices
- **Audit Trail**: Comprehensive logging of all authentication and authorization events

### Key Concepts

#### Authentication vs Authorization
- **Authentication**: Verifying who the user is (login, token validation)
- **Authorization**: Verifying what the user can do (permissions, roles)

#### Token Types
- **Access Token**: Short-lived JWT for API access (default: 60 minutes)
- **Refresh Token**: Long-lived token for obtaining new access tokens (default: 7 days)

#### Permission Model
- **Roles**: Groups of permissions (e.g., Admin, Manager, User)
- **Permissions**: Specific resource + action combinations (e.g., "orders:create", "products:read")
- **User Permissions**: Direct permissions granted to individual users (override role permissions)

## Architecture

### System Flow

```
┌─────────────┐
│   Client    │
│ (FO/BO/App) │
└──────┬──────┘
       │
       │ 1. Login Request (username, password)
       ▼
┌─────────────────────────────────────────────────┐
│              Backend API                        │
│  ┌──────────────────────────────────────────┐  │
│  │        Auth Endpoints                    │  │
│  │  POST /api/auth/login                    │  │
│  │  POST /api/auth/register                 │  │
│  │  POST /api/auth/logout                   │  │
│  │  POST /api/auth/refresh                  │  │
│  │  POST /api/auth/change-password          │  │
│  └────────────────┬─────────────────────────┘  │
│                   │                             │
│                   ▼                             │
│  ┌──────────────────────────────────────────┐  │
│  │      CQRS Handlers (Commands/Queries)    │  │
│  │  - LoginCommandHandler                   │  │
│  │  - RegisterCommandHandler                │  │
│  │  - GetUserPermissionsQueryHandler        │  │
│  └────────────────┬─────────────────────────┘  │
│                   │                             │
│                   ▼                             │
│  ┌──────────────────────────────────────────┐  │
│  │           Auth Services                  │  │
│  │  - JwtService (token generation)         │  │
│  │  - PasswordHasher (BCrypt)               │  │
│  │  - PermissionService (authorization)     │  │
│  │  - AuditService (logging)                │  │
│  └────────────────┬─────────────────────────┘  │
│                   │                             │
│                   ▼                             │
│  ┌──────────────────────────────────────────┐  │
│  │      ProcureFreshDbContext (EF Core)     │  │
│  └────────────────┬─────────────────────────┘  │
└───────────────────┼─────────────────────────────┘
                    │
                    ▼
       ┌────────────────────────┐
       │   PostgreSQL Database  │
       │  - users               │
       │  - roles               │
       │  - permissions         │
       │  - user_roles          │
       │  - role_permissions    │
       │  - user_permissions    │
       │  - refresh_tokens      │
       │  - login_sessions      │
       │  - login_history       │
       │  - audit_logs          │
       └────────────────────────┘
```

## Auth API Endpoints

The backend exposes authentication endpoints at `/api/auth`.

### Authentication Operations

#### POST /api/auth/login
User login with username/email and password.

**Request:**
```json
{
  "login": "john.doe@example.com",
  "password": "SecureP@ssw0rd",
  "deviceInfo": "iPhone 15 Pro, iOS 17.5"
}
```

**Response:**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "a7f3c2e8d9b1...",
  "expiresIn": 3600,
  "user": {
    "id": "USR-2025100001",
    "username": "johndoe",
    "email": "john.doe@example.com",
    "firstName": "John",
    "lastName": "Doe"
  }
}
```

#### POST /api/auth/register
New user registration.

**Request:**
```json
{
  "username": "johndoe",
  "email": "john.doe@example.com",
  "password": "SecureP@ssw0rd",
  "firstName": "John",
  "lastName": "Doe"
}
```

**Response:**
```json
{
  "id": "USR-2025100001",
  "username": "johndoe",
  "email": "john.doe@example.com",
  "message": "User registered successfully"
}
```

#### POST /api/auth/logout
Logout and invalidate current session.

**Request Headers:**
```
Authorization: Bearer {accessToken}
```

**Request:**
```json
{
  "refreshToken": "a7f3c2e8d9b1..."
}
```

**Response:**
```json
{
  "message": "Logged out successfully"
}
```

#### POST /api/auth/refresh
Refresh access token using refresh token.

**Request:**
```json
{
  "refreshToken": "a7f3c2e8d9b1..."
}
```

**Response:**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "b8g4d3f9e0c2...",
  "expiresIn": 3600
}
```

#### POST /api/auth/change-password
Change user password.

**Request Headers:**
```
Authorization: Bearer {accessToken}
```

**Request:**
```json
{
  "currentPassword": "OldP@ssw0rd",
  "newPassword": "NewSecureP@ssw0rd"
}
```

**Response:**
```json
{
  "message": "Password changed successfully"
}
```

### User Information

#### GET /api/auth/users/{userId}
Get user by ID.

**Request Headers:**
```
Authorization: Bearer {accessToken}
```

**Response:**
```json
{
  "id": "USR-2025100001",
  "username": "johndoe",
  "email": "john.doe@example.com",
  "firstName": "John",
  "lastName": "Doe",
  "isActive": true,
  "createdAt": "2025-10-20T10:30:00Z"
}
```

#### GET /api/auth/users/{userId}/permissions
Get all permissions for a user (combined from roles and direct permissions).

**Request Headers:**
```
Authorization: Bearer {accessToken}
```

**Response:**
```json
{
  "userId": "USR-2025100001",
  "permissions": [
    "orders:create",
    "orders:read",
    "orders:update",
    "products:read",
    "reports:read"
  ]
}
```

#### GET /api/auth/users/{userId}/roles
Get all roles for a user.

**Request Headers:**
```
Authorization: Bearer {accessToken}
```

**Response:**
```json
{
  "userId": "USR-2025100001",
  "roles": [
    {
      "id": "ROL-001",
      "name": "Manager",
      "description": "Can manage orders and view reports"
    }
  ]
}
```

#### GET /api/auth/users/{userId}/sessions
Get all active sessions for a user.

**Request Headers:**
```
Authorization: Bearer {accessToken}
```

**Response:**
```json
{
  "userId": "USR-2025100001",
  "sessions": [
    {
      "id": "SES-2025100001",
      "deviceInfo": "iPhone 15 Pro, iOS 17.5",
      "ipAddress": "192.168.1.100",
      "userAgent": "Mozilla/5.0...",
      "isActive": true,
      "loginAt": "2025-10-20T10:30:00Z",
      "lastActivityAt": "2025-10-20T14:45:00Z"
    }
  ]
}
```

### Authorization

#### POST /api/auth/check-permission
Check if user has specific permission.

**Request Headers:**
```
Authorization: Bearer {accessToken}
```

**Request:**
```json
{
  "userId": "USR-2025100001",
  "resource": "orders",
  "action": "create"
}
```

**Response:**
```json
{
  "hasPermission": true,
  "permission": "orders:create"
}
```

## CQRS Pattern Implementation

Auth operations follow CQRS pattern with separation of Commands (writes) and Queries (reads).

### Commands (Write Operations)

#### LoginCommand
```csharp
public record LoginCommand(
    string Login,           // Username or email
    string Password,
    string? DeviceInfo
) : IRequest<LoginResult>;

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IAuthDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;
    private readonly IAuditService _auditService;

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // 1. Find user by username or email
        // 2. Verify password
        // 3. Generate tokens
        // 4. Create session
        // 5. Log audit event
        // 6. Return result
    }
}
```

#### RegisterCommand
```csharp
public record RegisterCommand(
    string Username,
    string Email,
    string Password,
    string? FirstName,
    string? LastName
) : IRequest<RegisterResult>;
```

#### LogoutCommand
```csharp
public record LogoutCommand(
    string UserId,
    string RefreshToken
) : IRequest<bool>;
```

#### RefreshTokenCommand
```csharp
public record RefreshTokenCommand(
    string RefreshToken
) : IRequest<RefreshTokenResult>;
```

#### ChangePasswordCommand
```csharp
public record ChangePasswordCommand(
    string UserId,
    string CurrentPassword,
    string NewPassword
) : IRequest<bool>;
```

### Queries (Read Operations)

#### GetUserByIdQuery
```csharp
public record GetUserByIdQuery(string UserId) : IRequest<UserDto>;
```

#### GetUserPermissionsQuery
```csharp
public record GetUserPermissionsQuery(string UserId) : IRequest<IEnumerable<string>>;
```

#### GetUserRolesQuery
```csharp
public record GetUserRolesQuery(string UserId) : IRequest<IEnumerable<RoleDto>>;
```

#### CheckPermissionQuery
```csharp
public record CheckPermissionQuery(
    string UserId,
    string Resource,
    string Action
) : IRequest<bool>;
```

#### GetLoginSessionsQuery
```csharp
public record GetLoginSessionsQuery(string UserId) : IRequest<IEnumerable<SessionDto>>;
```

## Auth Services

### Core Services

#### JwtService
Handles JWT token generation and validation.

```csharp
public interface IJwtService
{
    string GenerateAccessToken(User user, IEnumerable<string> permissions);
    string GenerateRefreshToken();
    ClaimsPrincipal ValidateToken(string token);
}
```

**Features:**
- Access token generation with user claims and permissions
- Refresh token generation (cryptographically secure random)
- Token validation and claims extraction
- Configurable expiration times

#### PasswordHasher
BCrypt password hashing and verification.

```csharp
public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);
}
```

**Features:**
- BCrypt hashing with salt (work factor 12)
- Constant-time comparison to prevent timing attacks
- Automatic salt generation

#### RefreshTokenHasher
SHA256 hashing for refresh tokens before database storage.

```csharp
public interface IRefreshTokenHasher
{
    string HashToken(string token);
    bool VerifyToken(string token, string hashedToken);
}
```

**Features:**
- SHA256 hashing for refresh tokens
- Additional security layer if database is compromised
- Constant-time comparison

#### PermissionService
Permission checking and aggregation.

```csharp
public interface IPermissionService
{
    Task<IEnumerable<string>> GetUserPermissionsAsync(string userId);
    Task<bool> HasPermissionAsync(string userId, string resource, string action);
    Task<bool> HasAnyPermissionAsync(string userId, params string[] permissions);
    Task<bool> HasAllPermissionsAsync(string userId, params string[] permissions);
}
```

**Features:**
- Aggregates permissions from roles and user-level permissions
- Caching for performance
- Supports wildcard permissions (e.g., "orders:*")

#### AuditService
Logging authentication and authorization events.

```csharp
public interface IAuditService
{
    Task LogLoginAttemptAsync(string login, bool success, string? ipAddress);
    Task LogLogoutAsync(string userId, string? ipAddress);
    Task LogPasswordChangeAsync(string userId, bool success);
    Task LogPermissionCheckAsync(string userId, string permission, bool granted);
}
```

**Features:**
- Comprehensive audit trail
- IP address tracking
- Success/failure logging
- Asynchronous for performance

## Database Schema

### Authentication Tables

#### users
User accounts with credentials and profile information.

```sql
CREATE TABLE users (
    id VARCHAR(64) PRIMARY KEY,
    username VARCHAR(64) UNIQUE NOT NULL,
    email VARCHAR(256) UNIQUE NOT NULL,
    password_hash VARCHAR(256) NOT NULL,
    first_name VARCHAR(256),
    last_name VARCHAR(256),
    is_active BOOLEAN DEFAULT true,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_users_username ON users(username);
CREATE INDEX idx_users_email ON users(email);
CREATE INDEX idx_users_is_active ON users(is_active);
```

#### refresh_tokens
Active refresh tokens for session management.

```sql
CREATE TABLE refresh_tokens (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token_hash VARCHAR(256) UNIQUE NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    revoked_at TIMESTAMPTZ,
    is_revoked BOOLEAN DEFAULT false
);

CREATE INDEX idx_refresh_tokens_user_id ON refresh_tokens(user_id);
CREATE INDEX idx_refresh_tokens_token_hash ON refresh_tokens(token_hash);
CREATE INDEX idx_refresh_tokens_expires_at ON refresh_tokens(expires_at);
```

#### login_sessions
Active user sessions with device and location tracking.

```sql
CREATE TABLE login_sessions (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    refresh_token_id VARCHAR(64) REFERENCES refresh_tokens(id) ON DELETE SET NULL,
    device_info VARCHAR(256),
    ip_address VARCHAR(64),
    user_agent TEXT,
    is_active BOOLEAN DEFAULT true,
    login_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    logout_at TIMESTAMPTZ,
    last_activity_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_login_sessions_user_id ON login_sessions(user_id);
CREATE INDEX idx_login_sessions_is_active ON login_sessions(is_active);
```

#### login_history
Historical record of all login attempts.

```sql
CREATE TABLE login_history (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) REFERENCES users(id) ON DELETE SET NULL,
    login_attempt VARCHAR(256) NOT NULL,  -- username or email attempted
    success BOOLEAN NOT NULL,
    failure_reason VARCHAR(256),
    ip_address VARCHAR(64),
    user_agent TEXT,
    attempted_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_login_history_user_id ON login_history(user_id);
CREATE INDEX idx_login_history_attempted_at ON login_history(attempted_at);
```

### Authorization Tables

#### roles
System roles (Admin, User, Manager, etc.).

```sql
CREATE TABLE roles (
    id VARCHAR(64) PRIMARY KEY,
    name VARCHAR(64) UNIQUE NOT NULL,
    description VARCHAR(256),
    is_active BOOLEAN DEFAULT true,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_roles_name ON roles(name);
```

#### permissions
Fine-grained permissions (resource + action combinations).

```sql
CREATE TABLE permissions (
    id VARCHAR(64) PRIMARY KEY,
    resource VARCHAR(64) NOT NULL,      -- e.g., "orders", "products"
    action VARCHAR(64) NOT NULL,        -- e.g., "create", "read", "update", "delete"
    description VARCHAR(256),
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(resource, action)
);

CREATE INDEX idx_permissions_resource ON permissions(resource);
CREATE INDEX idx_permissions_action ON permissions(action);
```

#### user_roles
Many-to-many relationship between users and roles.

```sql
CREATE TABLE user_roles (
    user_id VARCHAR(64) NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role_id VARCHAR(64) NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    assigned_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    assigned_by VARCHAR(64) REFERENCES users(id) ON DELETE SET NULL,
    PRIMARY KEY (user_id, role_id)
);

CREATE INDEX idx_user_roles_user_id ON user_roles(user_id);
CREATE INDEX idx_user_roles_role_id ON user_roles(role_id);
```

#### role_permissions
Many-to-many relationship between roles and permissions.

```sql
CREATE TABLE role_permissions (
    role_id VARCHAR(64) NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    permission_id VARCHAR(64) NOT NULL REFERENCES permissions(id) ON DELETE CASCADE,
    assigned_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (role_id, permission_id)
);

CREATE INDEX idx_role_permissions_role_id ON role_permissions(role_id);
CREATE INDEX idx_role_permissions_permission_id ON role_permissions(permission_id);
```

#### user_permissions
Direct permissions granted to individual users.

```sql
CREATE TABLE user_permissions (
    user_id VARCHAR(64) NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    permission_id VARCHAR(64) NOT NULL REFERENCES permissions(id) ON DELETE CASCADE,
    assigned_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    assigned_by VARCHAR(64) REFERENCES users(id) ON DELETE SET NULL,
    PRIMARY KEY (user_id, permission_id)
);

CREATE INDEX idx_user_permissions_user_id ON user_permissions(user_id);
CREATE INDEX idx_user_permissions_permission_id ON user_permissions(permission_id);
```

### Audit Tables

#### audit_logs
Comprehensive audit trail of all auth events.

```sql
CREATE TABLE audit_logs (
    id VARCHAR(64) PRIMARY KEY,
    user_id VARCHAR(64) REFERENCES users(id) ON DELETE SET NULL,
    event_type VARCHAR(64) NOT NULL,    -- LOGIN, LOGOUT, PASSWORD_CHANGE, etc.
    event_data JSONB,
    ip_address VARCHAR(64),
    user_agent TEXT,
    success BOOLEAN,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_audit_logs_user_id ON audit_logs(user_id);
CREATE INDEX idx_audit_logs_event_type ON audit_logs(event_type);
CREATE INDEX idx_audit_logs_created_at ON audit_logs(created_at);
```

## Security Features

### Password Security

**BCrypt Hashing:**
- Industry-standard password hashing algorithm
- Work factor: 12 (2^12 = 4096 rounds)
- Automatic salt generation
- Resistant to rainbow table attacks

```csharp
// Hashing
var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);

// Verification
var isValid = BCrypt.Net.BCrypt.Verify(password, hashedPassword);
```

### Token Security

**JWT Access Tokens:**
- Short-lived (default: 60 minutes)
- Contains user claims and permissions
- Signed with HMAC-SHA256
- Cannot be revoked (use short expiration)

**Refresh Tokens:**
- Long-lived (default: 7 days)
- Stored in database (can be revoked)
- SHA256 hashed before storage
- One-time use with automatic rotation

**Token Rotation:**
```
Client → Backend: Login
Backend → Client: Access Token (60min) + Refresh Token A

[After 50 minutes]
Client → Backend: Refresh with Token A
Backend:
  1. Validate Token A
  2. Revoke Token A
  3. Generate Token B
Backend → Client: New Access Token (60min) + Refresh Token B
```

### Session Management

**Features:**
- Track multiple concurrent sessions per user
- Device information (type, OS, browser)
- IP address tracking
- Last activity timestamp
- Manual session revocation
- Automatic cleanup of expired sessions

### Audit Trail

**Logged Events:**
- Login attempts (success and failure)
- Logout events
- Password changes
- Permission checks
- Token refreshes
- Session creation and termination

**Audit Data:**
- User ID
- Event type
- Timestamp
- IP address
- User agent
- Event-specific data (JSON)

### Protection Against Common Attacks

**Timing Attacks:**
- Constant-time password comparison
- Constant-time token comparison

**Brute Force:**
- Password complexity requirements
- Account lockout after failed attempts (configurable)
- Rate limiting on login endpoint

**Token Theft:**
- Refresh tokens hashed before storage
- Token rotation on each refresh
- Bind sessions to device/IP (optional)

**SQL Injection:**
- Parameterized queries via EF Core
- No raw SQL for auth operations

**XSS/CSRF:**
- HTTP-only cookies for tokens (if using cookies)
- CSRF tokens for state-changing operations
- Content Security Policy headers

## Frontend Integration

### Auth Service (Next.js)

```typescript
// frontend/apps/fo/src/lib/auth.ts
import { api } from './api';

export interface LoginRequest {
  login: string;
  password: string;
  deviceInfo?: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
  user: {
    id: string;
    username: string;
    email: string;
    firstName?: string;
    lastName?: string;
  };
}

class AuthService {
  private readonly TOKEN_KEY = 'access_token';
  private readonly REFRESH_TOKEN_KEY = 'refresh_token';

  async login(credentials: LoginRequest): Promise<AuthResponse> {
    const response = await api.post<AuthResponse>('/api/auth/login', {
      ...credentials,
      deviceInfo: this.getDeviceInfo(),
    });

    this.setTokens(response.accessToken, response.refreshToken);
    return response;
  }

  async logout(): Promise<void> {
    const refreshToken = this.getRefreshToken();
    if (refreshToken) {
      await api.post('/api/auth/logout', { refreshToken });
    }
    this.clearTokens();
  }

  async refreshToken(): Promise<AuthResponse> {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) {
      throw new Error('No refresh token available');
    }

    const response = await api.post<AuthResponse>('/api/auth/refresh', {
      refreshToken,
    });

    this.setTokens(response.accessToken, response.refreshToken);
    return response;
  }

  getAccessToken(): string | null {
    return localStorage.getItem(this.TOKEN_KEY);
  }

  getRefreshToken(): string | null {
    return localStorage.getItem(this.REFRESH_TOKEN_KEY);
  }

  private setTokens(accessToken: string, refreshToken: string): void {
    localStorage.setItem(this.TOKEN_KEY, accessToken);
    localStorage.setItem(this.REFRESH_TOKEN_KEY, refreshToken);
  }

  private clearTokens(): void {
    localStorage.removeItem(this.TOKEN_KEY);
    localStorage.removeItem(this.REFRESH_TOKEN_KEY);
  }

  private getDeviceInfo(): string {
    return `${navigator.platform}, ${navigator.userAgent}`;
  }
}

export const authService = new AuthService();
```

### Login Page

```typescript
// frontend/apps/fo/src/app/(auth)/login/page.tsx
'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { authService } from '@/lib/auth';

export default function LoginPage() {
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const router = useRouter();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      await authService.login({ login, password });
      router.push('/dashboard');
    } catch (err) {
      setError('Invalid username or password');
    } finally {
      setLoading(false);
    }
  };

  return (
    <form onSubmit={handleSubmit}>
      <input
        type="text"
        value={login}
        onChange={(e) => setLogin(e.target.value)}
        placeholder="Username or Email"
      />
      <input
        type="password"
        value={password}
        onChange={(e) => setPassword(e.target.value)}
        placeholder="Password"
      />
      {error && <p className="error">{error}</p>}
      <button type="submit" disabled={loading}>
        {loading ? 'Logging in...' : 'Login'}
      </button>
    </form>
  );
}
```

## Mobile Integration

### Auth Service (Flutter)

```dart
// mobile/pcf_mobile/lib/data/datasources/remote/auth_remote_datasource.dart
import 'package:http/http.dart' as http;
import 'dart:convert';

class AuthRemoteDataSource {
  final http.Client client;
  final String baseUrl;

  AuthRemoteDataSource({
    required this.client,
    required this.baseUrl,
  });

  Future<AuthResponse> login({
    required String login,
    required String password,
    String? deviceInfo,
  }) async {
    final response = await client.post(
      Uri.parse('$baseUrl/api/auth/login'),
      headers: {'Content-Type': 'application/json'},
      body: jsonEncode({
        'login': login,
        'password': password,
        'deviceInfo': deviceInfo ?? _getDeviceInfo(),
      }),
    );

    if (response.statusCode == 200) {
      return AuthResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Login failed');
    }
  }

  Future<void> logout(String refreshToken) async {
    final accessToken = await _getAccessToken();
    final response = await client.post(
      Uri.parse('$baseUrl/api/auth/logout'),
      headers: {
        'Content-Type': 'application/json',
        'Authorization': 'Bearer $accessToken',
      },
      body: jsonEncode({'refreshToken': refreshToken}),
    );

    if (response.statusCode != 200) {
      throw Exception('Logout failed');
    }
  }

  Future<AuthResponse> refreshToken(String refreshToken) async {
    final response = await client.post(
      Uri.parse('$baseUrl/api/auth/refresh'),
      headers: {'Content-Type': 'application/json'},
      body: jsonEncode({'refreshToken': refreshToken}),
    );

    if (response.statusCode == 200) {
      return AuthResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Token refresh failed');
    }
  }

  String _getDeviceInfo() {
    // Implementation to get device info
    return 'Flutter App, ${Platform.operatingSystem}';
  }

  Future<String?> _getAccessToken() async {
    // Get from secure storage
  }
}
```

## Implementation Examples

### Example: Check Permission Before Action

**Backend (Middleware):**
```csharp
public class PermissionAuthorizationMiddleware
{
    private readonly RequestDelegate _next;

    public async Task InvokeAsync(
        HttpContext context,
        IPermissionService permissionService)
    {
        var userId = context.User.FindFirstValue("userId");
        var endpoint = context.GetEndpoint();

        var requiredPermission = endpoint?.Metadata
            .GetMetadata<RequirePermissionAttribute>();

        if (requiredPermission != null && userId != null)
        {
            var hasPermission = await permissionService.HasPermissionAsync(
                userId,
                requiredPermission.Resource,
                requiredPermission.Action
            );

            if (!hasPermission)
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "Insufficient permissions"
                });
                return;
            }
        }

        await _next(context);
    }
}

// Usage on endpoint
[RequirePermission("orders", "create")]
app.MapPost("/api/orders", CreateOrderHandler);
```

**Frontend:**
```typescript
// Check permission before showing UI
const { data: hasPermission } = useQuery({
  queryKey: ['permission', 'orders', 'create'],
  queryFn: () => checkPermission('orders', 'create'),
});

return (
  <>
    {hasPermission && (
      <Button onClick={createOrder}>Create Order</Button>
    )}
  </>
);
```

## Best Practices

### Password Requirements
- Minimum 8 characters
- At least one uppercase letter
- At least one lowercase letter
- At least one number
- At least one special character

### Token Management
- Store access tokens in memory (not localStorage)
- Store refresh tokens in httpOnly cookies or secure storage
- Implement automatic token refresh before expiration
- Clear tokens on logout

### Session Security
- Limit concurrent sessions per user
- Implement session timeout
- Allow users to view and revoke active sessions
- Log all session-related events

### Permission Design
- Use resource:action format (e.g., "orders:create")
- Support wildcard permissions (e.g., "orders:*" for all order operations)
- Implement permission inheritance through roles
- Cache permission checks for performance

### Audit Compliance
- Log all authentication attempts
- Log all authorization checks
- Store audit logs for minimum required period
- Implement log retention policy
- Protect audit logs from tampering

## Additional Resources

- [CLAUDE.md](CLAUDE.md) - Architectural overview
- [DATABASE.md](DATABASE.md) - Database setup and configuration
- [DEVELOPMENT.md](DEVELOPMENT.md) - Development and testing
- [TECHNICAL.md](TECHNICAL.md) - Implementation details
