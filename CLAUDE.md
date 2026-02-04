# CLAUDE.md

This file provides architectural guidance and requirements to Claude Code (claude.ai/code) when working with code in this repository.

> 📘 **Quick Links:**
> - [DEVELOPMENT.md](DEVELOPMENT.md) - Development commands, debugging, and workflows
> - [DEVELOPMENT_GUIDELINES.md](DEVELOPMENT_GUIDELINES.md) - **⚠️ Coding standards and best practices (MUST READ)**
> - [STRUCTURE.md](STRUCTURE.md) - Detailed project structure for all components
> - [DATABASE.md](DATABASE.md) - Database setup, configuration, key generation, and maintenance
> - [AUTHENTICATION.md](AUTHENTICATION.md) - Authentication, authorization, and security
> - [TECHNICAL.md](TECHNICAL.md) - Detailed technical implementation and patterns
> - [DEBUGGING_GUIDE.md](DEBUGGING_GUIDE.md) - Comprehensive debugging guide

## Table of Contents
- [Project Architecture](#project-architecture)
- [Business Flow](#business-flow)
- [Technology Stack](#technology-stack)
- [Authentication & Authorization System](#authentication--authorization-system)
- [Entity Framework & Database Architecture](#entity-framework--database-architecture)
- [🔴 Critical Development Requirements](#-critical-development-requirements)
- [Important Architectural Notes](#important-architectural-notes)
- [Mobile Operation Modes & Offline Support](#mobile-operation-modes--offline-support)
- [Mobile Development Guidelines](#mobile-development-guidelines)
- [Backend Logging System](#backend-logging-system)

## Project Architecture

ProcureFresh is a procurement management system with a modern multi-tier monorepo architecture:

- **Backend API** (`backend/PCF.API/`): .NET 9.0 Web API with Clean Architecture, CQRS, and Entity Framework Core
- **Front Office** (`frontend/apps/fo/`): Next.js 14+ with TypeScript for end users
- **Back Office** (`frontend/apps/bo/`): Next.js 14+ with TypeScript for administrators
- **Mobile Application** (`mobile/pcf_mobile/`): Flutter app with offline-first, multi-language support, and VS Code debugging
- **Database Scripts** (`dbscript/`): Structured PostgreSQL scripts with versioning convention

The system follows clean architecture principles across all tiers with health-first design, comprehensive monitoring, type-safe development, and sophisticated tooling.

> 📘 **See**: [STRUCTURE.md](STRUCTURE.md) for complete project structure details

## Business Flow

ProcureFresh manages the complete procurement cycle from customer orders to delivery:

1. **Customer Order Reception** - รับคำสั่งซื้อจากลูกค้า (รายวัน/รายรอบ)
2. **Automatic PR Generation** - คำนวณความต้องการและสร้าง Purchase Requisition อัตโนมัติ
3. **Purchase Order Creation** - แปลง PR เป็น PO ส่งให้ Supplier
4. **Goods Receipt & Inventory** - รับสินค้าเข้าคลังพร้อมจัดการต้นทุน (FIFO/AVG)
5. **Delivery Distribution** - จัดกระจายตามลูกค้าแบ่งเป็นรอบส่ง
6. **Reporting & Export** - ออกรายงานแบบ Matrix (สินค้า × ลูกค้า)

> 📘 **See**: [Business Flow Process](TECHNICAL.md#business-flow-process) in TECHNICAL.md for detailed workflow diagrams, step-by-step breakdowns, and business rules

## Technology Stack

### Backend Architecture
- **.NET 9.0** with minimal APIs and clean architecture
- **Entity Framework Core 9.0** with PostgreSQL (Npgsql)
- **Authentication & Authorization**: JWT-based auth with CQRS pattern, role-based and permission-based access control
- **CQRS Pattern**: Commands (writes) and Queries (reads) with dedicated handlers for Auth operations
- **Auth Services**: JwtService, PasswordHasher, PermissionService, AuditService for comprehensive security
- **Health Check System**: Comprehensive `/healthstatus` endpoint monitoring backend and database
- **Service-based Design**: HealthCheckService, DatabaseExtensions pattern
- **Automatic Migrations**: Graceful database setup with failure handling

### Frontend (Next.js - Identical for BO/FO)
- **Next.js 14+** with App Router and TypeScript 5+
- **React 18+** with Server and Client Components
- **TanStack Query** for server state management
- **Tailwind CSS** with shadcn/ui components
- **React Hook Form + Zod** for form validation
- **next-intl** for Thai/English internationalization
- **Code Quality**: ESLint + Prettier

### Mobile Architecture (Flutter)
- **Clean Architecture**: Separation of concerns with Core, Data, Domain, and Presentation layers
- **Offline-First Design**: Full offline support with automatic synchronization
- **Operation Modes**: Three modes (Hybrid, Online Only, Offline Only) configurable per user
- **Multi-language Support**: Thai/English with flutter_localizations and persistent language preferences
- **Global State Management**: Provider pattern with multiple providers for different concerns
- **Dynamic Theme System**: Multiple themes (Natural Fresh, Earth Tone, Ocean Blue, GOJO) with persistent theme selection
- **Health Integration**: Real-time backend status monitoring via `/healthstatus`
- **Responsive Design**: Layout adaptation for different screen sizes and orientations
- **Network Management**: Connectivity checking before API calls with graceful degradation
- **Sync Engine**: Automatic background synchronization with conflict resolution
- **Material Design 3**: Modern UI components with adaptive theming

> 📘 **See**: [STRUCTURE.md](STRUCTURE.md) for complete project structure and [TECHNICAL.md](TECHNICAL.md) for implementation details

## Authentication & Authorization System

ProcureFresh implements a comprehensive JWT-based authentication and authorization system with CQRS pattern.

### Key Features
- **JWT Authentication**: Access tokens (60 min) and refresh tokens (7 days)
- **Role-Based Access Control (RBAC)**: Multiple roles per user with cascading permissions
- **Permission-Based Authorization**: Fine-grained resource:action permissions
- **Session Management**: Multi-device session tracking with device fingerprinting
- **Security**: BCrypt password hashing, SHA256 refresh token hashing, token rotation
- **Audit Trail**: Comprehensive logging of all authentication events

### Quick Overview

**10 Auth Endpoints** at `/api/auth`:
- Login, Register, Logout, Refresh Token, Change Password
- Get User, Get Permissions, Get Roles, Get Sessions
- Check Permission

**CQRS Pattern**: Separate Commands (writes) and Queries (reads) for scalability

**Database**: 10 tables (users, roles, permissions, refresh_tokens, login_sessions, etc.)

> 📘 **See**: [AUTHENTICATION.md](AUTHENTICATION.md) for complete authentication and authorization documentation including API details, security features, CQRS implementation, and integration examples

## Entity Framework & Database Architecture

### Database Schema Management
The project maintains **strict synchronization** between SQL schema files in `dbscript/` and Entity Framework models:

**Critical Pattern**: All Entity Framework entities must exactly match the SQL schema files:
- Column names must use `[Column("database_column_name")]` attributes
- Data types must match precisely (varchar(64) → MaxLength(64), numeric(18,3) → TypeName = "numeric(18,3)")
- Primary keys must match exactly (simple vs composite keys)
- Default values should be removed from entities when handled by database triggers

### 🚨 MANDATORY Entity Property Initialization Rules

**Database-Generated Fields** (Primary Keys, Foreign Keys): Use `= null!` to indicate database will provide the value
```csharp
public string Id { get; set; } = null!;
public string UserId { get; set; } = null!;
```

**Required Non-Nullable Fields** (user-provided data): Use `= null!`
```csharp
public string Username { get; set; } = null!;
public string Email { get; set; } = null!;
```

**❌ NEVER use `= string.Empty`** - This tells EF Core to include the field in INSERT, causing FK constraint violations with trigger-generated IDs

**Optional Nullable Fields**: Use `?` without initialization
```csharp
public string? DeviceInfo { get; set; }
```

**Timestamps with Defaults**: Can use `= DateTime.UtcNow` only if EF Core manages the value
```csharp
public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // Only if not trigger-managed
```

### Why `null!` instead of `string.Empty`

- `= null!` tells EF Core: "Database will provide this value, exclude from INSERT"
- `= string.Empty` tells EF Core: "Include this field in INSERT with empty string value"
- With trigger-generated IDs, using `string.Empty` causes FK constraints to fail because the ID hasn't been generated yet

### Database Insert Operations

- **NEVER manually set Primary Key values** - PKs are automatically generated by database triggers
- **Only specify required columns** - Do not include columns with default values or auto-generated fields in INSERT statements
- **Trigger-managed fields**: Primary keys (`id`), timestamps (`created_at`, `updated_at`), audit fields are handled by database
- **Entity Framework**: When using EF Core, only set properties that have explicit user-provided values

> 📘 **See**: [Database Insert Patterns](TECHNICAL.md#database-insert-patterns) in TECHNICAL.md for code examples
> 📘 **See**: [TROUBLESHOOTING_FK_CONSTRAINT.md](TROUBLESHOOTING_FK_CONSTRAINT.md) for detailed explanation of why `null!` is required

### Key Generation System

Sophisticated multi-table system for auto-generating custom primary keys with PostgreSQL triggers.

**Features:**
- Custom key formats with placeholders (PREFIX, YEAR, MONTH, DAY, RUNNO, SUFFIX)
- Automatic reset periods (daily, weekly, monthly, yearly, or never)
- Parent-child key relationships
- Thread-safe with PostgreSQL locking

**Example Keys:**
- `USR-2025100001` - User ID (year-month-sequence, monthly reset)
- `ORD-20251020-0001` - Order ID (date-based, daily reset)
- `PRD-0001` - Product ID (simple sequence, never reset)
- `ORD-20251020-0001-001` - Order line (parent-child relationship)

**Four Core Tables:**
- `key_config` - Key format configuration per table
- `key_generated` - Running number tracking
- `key_parent_tracker` - Parent-child relationships
- `key_config_child` - Parent-child configuration

> 📘 **See**: [DATABASE.md - Key Generation System](DATABASE.md#key-generation-system) for complete documentation including table schemas, PostgreSQL functions, Entity Framework configuration, and usage examples

### Entity Framework Configuration Pattern

The project uses **IEntityTypeConfiguration<T>** pattern with separated configuration files for clean, maintainable Entity Framework setup.

**Architecture:**
- **PCFDbContext** (~50 lines) - Minimal DbContext with DbSet declarations only
- **Auto-Discovery** - Uses `ApplyConfigurationsFromAssembly()` to find all configurations
- **Separated Configs** - Each entity has its own configuration file
- **Domain Organization** - Configurations grouped by domain (Auth/, Master/, Inventory/)

**File Structure:**
```
PCF.Infrastructure/Data/
├── PCFDbContext.cs                    # Main DbContext (minimal)
└── Configurations/
    ├── Auth/                          # Auth domain configs
    │   ├── UserConfig.cs
    │   ├── RoleConfig.cs
    │   └── ...
    └── Master/                        # Master data configs
        ├── UomConfig.cs
        ├── ProductConfig.cs
        └── ...
```

**Naming Conventions:**
- DbContext: `PCFDbContext` (short and concise)
- Config Files: `{EntityName}Config.cs` (NOT Configuration)
- Namespace: `PCF.Infrastructure.Data.Configurations.{Domain}`

**Primary Key Configuration (CRITICAL):**
```csharp
// All primary keys MUST use this pattern (database-generated via triggers)
builder.Property(e => e.Id)
    .HasColumnType("character varying")
    .HasColumnName("id")
    .ValueGeneratedOnAdd()
    .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
```

**Computed Properties (MUST IGNORE):**
```csharp
// Always ignore properties with only getter (no setter)
builder.Ignore(u => u.FullName);
builder.Ignore(u => u.IsLocked);
builder.Ignore(al => al.OldValues);  // For JSON deserialized properties
```

**JSON Properties Pattern:**
```csharp
// Map JSON string property, ignore computed dictionary
builder.Property(al => al.OldValuesJson)
    .HasColumnName("old_values")
    .HasColumnType("jsonb");

builder.Ignore(al => al.OldValues);
```

**Common Patterns:**
- Special timestamp fields: `AssignedAt`, `GrantedAt`, `StartedAt` (not always CreatedAt/UpdatedAt)
- LoginHistory: `Successful` (not Success), `LoginAt`, `LogoutAt`
- UserPermission: Has `Granted`, `GrantedAt`, `GrantedBy`, `ExpiresAt`
- LoginSession: Has `StartedAt`, `LastActivityAt` instead of CreatedAt/UpdatedAt

> 📘 **See**: [ENTITY_FRAMEWORK_CONFIGURATION.md](backend/ENTITY_FRAMEWORK_CONFIGURATION.md) for complete guidelines including:
> - Configuration file templates
> - Property mapping patterns
> - Relationship configuration
> - Index configuration
> - Common errors and solutions
> - PostgreSQL-specific features
> - Testing procedures
> - Refactoring history

## 🔴 Critical Development Requirements

> ⚠️ **MUST READ**: These requirements are derived from real issues encountered during development. Following these prevents critical bugs.
>
> 📘 **Full Documentation**: [DEVELOPMENT_GUIDELINES.md](DEVELOPMENT_GUIDELINES.md) - Complete coding standards and best practices

### 🔴 CRITICAL (Must Do)

#### 1. Logout MUST Send Refresh Token
**Problem:** Without refresh token, logout fails silently and no data is recorded in database.

```typescript
// ✅ Correct - Include refreshToken
await authApi.logout(userId, refreshToken);

// ❌ Wrong - Missing refreshToken
await authApi.logout(userId);  // No logout data recorded!
```

**Backend Requirements:**
- Deactivate session (`session.Active = false`)
- Record logout timestamp (`loginHistory.LogoutAt`)
- Revoke refresh token (`refreshToken.RevokedAt`)
- Log audit trail

> 📘 **See**: [DEVELOPMENT_GUIDELINES.md - Session Management](DEVELOPMENT_GUIDELINES.md#11-session--token-management)

#### 2. Password Input MUST Have Show/Hide Toggle
**Problem:** Users make typing errors without visual feedback.

```typescript
// ✅ Correct implementation
const [showPassword, setShowPassword] = useState(false);

<div className="relative">
  <input type={showPassword ? 'text' : 'password'} className="pr-12" />
  <button type="button" onClick={() => setShowPassword(!showPassword)}>
    {showPassword ? <EyeSlashIcon /> : <EyeIcon />}
  </button>
</div>
```

> 📘 **See**: [DEVELOPMENT_GUIDELINES.md - Password Security](DEVELOPMENT_GUIDELINES.md#12-password-security)

#### 3. All Sensitive Operations MUST Log Audit Trail
**Required Operations:**
- Profile changes
- Password changes
- Theme preferences
- Login/Logout events

```csharp
// ✅ Always log sensitive operations
await _auditService.LogActivityAsync(
    userId, username, "User.UpdateProfile",
    "User", userId, "UPDATE",
    oldValues, newValues, ipAddress, null
);
```

> 📘 **See**: [DEVELOPMENT_GUIDELINES.md - Audit Trail](DEVELOPMENT_GUIDELINES.md#42-audit-trail-requirements)

### 🟡 IMPORTANT (Should Do)

#### 4. Validate on Both Frontend and Backend
- Frontend validation for UX
- Backend validation for security
- Never trust client data

#### 5. Use Optimistic Updates for Better UX
```typescript
// Update UI immediately, sync with backend asynchronously
changeTheme(theme);  // Immediate
await authApi.updateTheme(userId, theme);  // Background
```

#### 6. Consistent Error Handling Pattern
```typescript
try {
  const response = await apiCall();
  if (response.success) {
    setMessage({ type: 'success', text: response.message });
  } else {
    setMessage({ type: 'error', text: response.message });
  }
} catch (error) {
  setMessage({ type: 'error', text: 'Operation failed' });
} finally {
  setIsLoading(false);
}
```

### 🟢 NICE TO HAVE (Recommended)

7. Loading states for all async operations
8. Success feedback for all user actions
9. Responsive design for all screen sizes

### Quick Reference Checklist

Before deploying any feature:
- [ ] Logout includes refresh token
- [ ] Password fields have show/hide toggle
- [ ] Sensitive operations logged to audit trail
- [ ] Validated on both frontend and backend
- [ ] Error messages are user-friendly
- [ ] Loading states implemented
- [ ] Success/error feedback provided

> 📘 **Complete Guidelines**: See [DEVELOPMENT_GUIDELINES.md](DEVELOPMENT_GUIDELINES.md) for detailed implementation patterns, code examples, and testing checklists.

## Important Architectural Notes

### Backend
- **Clean Architecture**: Multi-project structure with Application, Domain, Infrastructure layers
- **CQRS Pattern**: Separate Commands (writes) and Queries (reads) for scalability
- **Domain Events**: Loose coupling with event-driven architecture
- **Repository Pattern**: Abstract data access with Specification pattern
- **Schema-First Development**: SQL schema in `dbscript/` is the source of truth
- **🚨 Entity Property Rule**: ALWAYS use `= null!` for database-generated and required fields, NEVER `= string.Empty`
- **Database-Driven Defaults**: Entity Framework entities avoid default values; database triggers handle automatic field population
- **Trigger-Based Key Generation**: NEVER manually set primary keys; database triggers automatically generate IDs
- **Minimal Insert Pattern**: Only specify user-provided column values in INSERT operations
- **EF Core Configuration**: Use `ValueGeneratedOnAdd()` + `SetBeforeSaveBehavior(Ignore)` for trigger-generated VARCHAR IDs

### Database Naming Conventions

**Column Naming Standards:**
- **Status Columns**: Use `active` (not `is_active`) for columns that track whether a record is active/inactive
  ```sql
  -- ✅ Correct
  active BOOLEAN DEFAULT true

  -- ❌ Incorrect
  is_active BOOLEAN DEFAULT true
  ```
- **Boolean Flags**: Use descriptive names without `is_` prefix for status columns
- **Indexes**: Update index names to reflect the correct column name
  ```sql
  CREATE INDEX idx_table_active ON table_name(active);
  ```
- **Consistency**: Apply this standard across all tables - existing and new

**Why `active` instead of `is_active`:**
- Shorter, cleaner column names
- Consistent with SQL naming conventions
- More readable in queries: `WHERE active = true` vs `WHERE is_active = true`
- Reduces verbosity in large queries with multiple tables

**Note**: API responses may use camelCase (`isActive`) for JSON, which is the correct pattern for API contracts.

### Frontend
- **Feature-Based Architecture**: Self-contained feature modules (orders, inventory, reports, master)
- **Type Safety**: TypeScript + Zod schemas throughout the application
- **Server Components**: Default to Server Components for better performance
- **React Query**: Server state management with automatic caching and revalidation
- **Form Validation**: React Hook Form + Zod for type-safe forms
- **UI Consistency**: shadcn/ui components with Tailwind CSS
- **Internationalization**: next-intl for Thai/English support
- **Monorepo Structure**: Shared packages for ui, types, and utilities

### Mobile
- **Clean Architecture**: Core, Data, Domain, Presentation layers
- **Offline-First Design**: Full offline support with automatic synchronization
- **Operation Modes**: Three distinct modes (Hybrid, Online Only, Offline Only)
- **Multi-Platform**: Single Flutter codebase for web, mobile, and desktop
- **Health-First Design**: Comprehensive monitoring from mobile to database

### Cross-Cutting Concerns
- **Backend-Centric Logging**: All logs stored on backend; mobile and frontend send log data
- **Environment Flexibility**: Platform-specific configuration (Next.js env vars, Flutter dart-define/.env)
- **Graceful Degradation**: Systems continue operating with component failures
- **Developer Experience**: Hot reload, type checking, automated tasks across all platforms
- **VS Code Integration**: Complete debugging setup with compound configurations

> 📘 **See**: [DEVELOPMENT.md](DEVELOPMENT.md) for commands, debugging, and workflows

## Mobile Operation Modes & Offline Support

### Three Operation Modes

The mobile application supports three distinct operation modes to accommodate different usage scenarios:

#### 🔄 **HYBRID MODE (Default - Recommended)**
- **Behavior**: Automatically switches between online and offline
- **Online**: Fetches data from server, caches locally, syncs immediately
- **Offline**: Uses local database, queues changes for later sync
- **Sync**: Automatic synchronization when connection restored
- **Use Cases**: General daily use, areas with intermittent connectivity
- **Best For**: Most users, field workers with occasional connectivity

#### ☁️ **ONLINE ONLY MODE**
- **Behavior**: Requires active internet connection at all times
- **Online**: All operations communicate directly with server
- **Offline**: Operations blocked, shows error messages
- **Sync**: Real-time sync (no queue needed)
- **Use Cases**: Office environments, sensitive operations requiring real-time data
- **Best For**: Users needing guaranteed data consistency, audit trails

#### 📴 **OFFLINE ONLY MODE**
- **Behavior**: Works completely offline, never syncs
- **Online**: Ignores internet connection
- **Offline**: All operations use local database only
- **Sync**: No synchronization (data stays local)
- **Use Cases**: Remote areas, field data collection, disconnected operations
- **Best For**: Users in areas without connectivity, standalone data collection

### Mode Configuration

Operation mode can be configured:
- **User-Configurable**: Users can switch modes via Settings → Operation Mode
- **Admin-Controlled**: Administrators can lock modes for specific users via backend API
- **Server-Managed**: Mode configuration fetched from server on app launch
- **Password-Protected**: Optional password requirement for mode changes
- **Persistent**: Mode choice saved locally and survives app restarts

> 📘 **See**: [Mobile Operation Mode Data Flows](TECHNICAL.md#mobile-operation-mode-data-flows) in TECHNICAL.md for detailed data flow in each mode
> 📘 **See**: [Sync Queue System Flow](TECHNICAL.md#sync-queue-system-flow) in TECHNICAL.md for sync queue processing and conflict resolution

## Mobile Development Guidelines

### Responsive Design Patterns
**CRITICAL**: All UI components MUST prevent overflow and be fully responsive across all screen sizes.

The mobile app implements adaptive layouts using:
- **LayoutBuilder**: Adapt layout based on available space
- **Flexible/Expanded**: Proper widget sizing within rows/columns
- **Text Overflow**: Ellipsis, fade, or clip to prevent overflow
- **Adaptive Spacing**: Scale padding/margins based on screen size
- **Breakpoint Logic**: Different layouts for different screen sizes
- **SingleChildScrollView**: Prevent overflow with scrolling
- **Constrained Heights**: Use `maxHeight` to prevent infinite expansion
- **SafeArea**: Respect device safe areas (notches, home indicators)
- **MediaQuery**: Access screen dimensions and orientation

> 📘 **See**: [Responsive Design Code Patterns](TECHNICAL.md#responsive-design-code-patterns) in TECHNICAL.md for mandatory overflow prevention rules and Flutter widget examples

### State Management Architecture
- **MultiProvider Setup**: LanguageProvider, HealthService, and ThemeProvider at app root level
- **Consumer Pattern**: UI rebuilds automatically when provider state changes
- **Persistent Storage**: Language and theme preferences saved via SharedPreferences
- **Reactive Updates**: Provider notifyListeners() triggers UI updates across app

### Theme System Implementation
- **Dynamic Theme Switching**: Four available themes with real-time switching
- **Theme Persistence**: User theme choice saved and restored on app launch
- **Global Theme Selector**: Reusable widget with compact and full display modes
- **Gradient Support**: Each theme includes custom gradient colors for backgrounds
- **Material Design Integration**: Themes integrate with Material Design 3 color schemes

> 📘 **See**: [Theme Color Palettes](TECHNICAL.md#theme-color-palettes) in TECHNICAL.md for complete color specifications

### Network & Health Monitoring
- **Connectivity Checking**: Validates network before API calls
- **Health Status Integration**: Real-time backend monitoring with visual feedback
- **Graceful Error Handling**: UI continues functioning when backend unavailable
- **Status Footer**: Persistent connection status display across all screens

## Backend Logging System

### Logging Philosophy
**All logs are stored on the backend, not on mobile devices**. Mobile apps only send log data to the backend for centralized monitoring, analytics, and troubleshooting.

### Logging Tables
The system uses 7 PostgreSQL logging tables:
1. **action_logs** - User actions & operations
2. **api_logs** - API request/response logs
3. **error_logs** - Errors & exceptions
4. **sync_logs** - Synchronization operations
5. **session_logs** - User sessions
6. **user_mode_configs** - Operation mode configuration
7. **mode_change_logs** - Mode change history

**Important Notes**:
- Use `TIMESTAMPTZ` for all timestamp columns to properly handle timezone conversions and store data in UTC
- Primary keys do NOT have DEFAULT values - they are generated by database triggers (same as other tables)

> 📘 **See**: [Backend Logging Examples](TECHNICAL.md#backend-logging-examples) in TECHNICAL.md for complete SQL table schemas and mobile implementation code

## Migration Plan

### Overview
Migrate from current simple structure to Clean Architecture with offline support over **13 weeks** in 8 phases.

The migration plan includes:
- **8 Phases**: Foundation Setup, Core Implementation, Data Layer Migration, Domain Layer, Presentation Layer Migration, Settings & Mode UI, Testing & Refinement, Cleanup & Documentation
- **Detailed Checklists**: Phase-by-phase task tracking
- **Important Guidelines**: Incremental migration, backwards compatibility, testing strategy, rollback plans
- **Example Migration**: Complete Products feature migration example showing current vs new structure

> 📘 **See**: [Migration Plan & Examples](TECHNICAL.md#migration-plan--examples) in TECHNICAL.md for complete phase breakdown, checklists, important notes, and feature migration examples

## Additional Resources

### Documentation
- **[DEVELOPMENT.md](DEVELOPMENT.md)** - Development commands, VS Code debugging, and workflows
- **[STRUCTURE.md](STRUCTURE.md)** - Detailed project structure for Backend, Frontend, and Mobile
- **[DATABASE.md](DATABASE.md)** - Database setup, configuration, key generation, migrations, and maintenance
- **[AUTHENTICATION.md](AUTHENTICATION.md)** - Authentication, authorization, security features, and API integration
- **[TECHNICAL.md](TECHNICAL.md)** - Detailed technical implementation and patterns
- **[DEBUGGING_GUIDE.md](DEBUGGING_GUIDE.md)** - Comprehensive debugging guide with examples
- **[TROUBLESHOOTING_FK_CONSTRAINT.md](TROUBLESHOOTING_FK_CONSTRAINT.md)** - Foreign key constraint troubleshooting

### Quick Start
1. Read [DEVELOPMENT.md](DEVELOPMENT.md) for setup and commands
2. Review [STRUCTURE.md](STRUCTURE.md) for project organization
3. Follow [DATABASE.md](DATABASE.md) for database setup and key generation
4. Understand [AUTHENTICATION.md](AUTHENTICATION.md) for auth implementation
5. Reference this file (CLAUDE.md) for architectural requirements
6. Consult [TECHNICAL.md](TECHNICAL.md) for implementation details
