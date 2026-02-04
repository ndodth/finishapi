# Entity Framework Configuration Guidelines

## Overview

This document defines the standards and conventions for Entity Framework Core configuration in the PCF (ProcureFresh) project. The project uses **IEntityTypeConfiguration<T>** pattern with separated configuration files for better maintainability and scalability.

## Project Information

- **Framework**: .NET 9.0 with Entity Framework Core 9.0
- **Database**: PostgreSQL (Npgsql provider)
- **Pattern**: IEntityTypeConfiguration<T> with auto-discovery
- **DbContext**: PCFDbContext (previously ProcureFreshDbContext)

---

## 1. DbContext Architecture

### 1.1 Main DbContext File

**Location**: `PCF.Infrastructure/Data/PCFDbContext.cs`

**Structure**:
```csharp
public class PCFDbContext : DbContext, IAuthDbContext
{
    public PCFDbContext(DbContextOptions<PCFDbContext> options) : base(options) { }

    // DbSet declarations
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<UOM> UOMs { get; set; } = null!;
    // ... other DbSets

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Auto-discover all IEntityTypeConfiguration<T> implementations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PCFDbContext).Assembly);
    }
}
```

**Key Points**:
- Keep the main DbContext file minimal (~50 lines)
- All DbSets must use `= null!;` initializer
- Use `ApplyConfigurationsFromAssembly()` for automatic configuration discovery
- No inline configuration in OnModelCreating

### 1.2 Naming Convention

- **DbContext Name**: PCFDbContext (short and concise)
- **Configuration Files**: `{EntityName}Config.cs` (NOT Configuration)
- **Namespace Pattern**: `PCF.Infrastructure.Data.Configurations.{Domain}`

---

## 2. Configuration File Organization

### 2.1 Folder Structure

```
PCF.Infrastructure/Data/
├── PCFDbContext.cs
└── Configurations/
    ├── Auth/                  # Authentication & Authorization
    │   ├── UserConfig.cs
    │   ├── RoleConfig.cs
    │   ├── PermissionConfig.cs
    │   ├── UserRoleConfig.cs
    │   ├── RolePermissionConfig.cs
    │   ├── UserPermissionConfig.cs
    │   ├── RefreshTokenConfig.cs
    │   ├── LoginSessionConfig.cs
    │   ├── LoginHistoryConfig.cs
    │   └── AuditLogConfig.cs
    ├── Master/                # Master Data
    │   ├── UomConfig.cs
    │   ├── ProductConfig.cs
    │   ├── SupplierConfig.cs
    │   └── SupplierProductConfig.cs
    ├── Inventory/             # Inventory Domain (future)
    └── Orders/                # Orders Domain (future)
```

### 2.2 Configuration File Template

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.Domain.Entities.{Domain};

namespace PCF.Infrastructure.Data.Configurations.{Domain};

public class {EntityName}Config : IEntityTypeConfiguration<{EntityName}>
{
    public void Configure(EntityTypeBuilder<{EntityName}> builder)
    {
        // 1. Table mapping
        builder.ToTable("{table_name}");

        // 2. Primary key configuration
        builder.Property(e => e.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // 3. Required properties
        builder.Property(e => e.Name)
            .HasColumnName("name")
            .HasMaxLength(256)
            .IsRequired();

        // 4. Optional properties
        builder.Property(e => e.Description)
            .HasColumnName("description");

        // 5. Properties with defaults
        builder.Property(e => e.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        // 6. Timestamp properties (if inherited from BaseAuditableEntity)
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at");

        // 7. Ignore computed properties
        builder.Ignore(e => e.ComputedProperty);

        // 8. Relationships
        builder.HasOne(e => e.RelatedEntity)
            .WithMany(r => r.Collection)
            .HasForeignKey(e => e.RelatedEntityId)
            .OnDelete(DeleteBehavior.Cascade);

        // 9. Indexes
        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Active);
    }
}
```

---

## 3. Entity Property Configuration Rules

### 3.1 Primary Key Configuration

**🚨 CRITICAL RULE**: All primary keys are database-generated via triggers. NEVER manually set ID values.

```csharp
builder.Property(e => e.Id)
    .HasColumnType("character varying")
    .HasColumnName("id")
    .ValueGeneratedOnAdd()
    .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
```

**Why this pattern**:
- `ValueGeneratedOnAdd()`: Tells EF Core the database will provide the value
- `SetBeforeSaveBehavior(PropertySaveBehavior.Ignore)`: Excludes ID from INSERT statements
- Database triggers handle ID generation using the key generation system

### 3.2 Entity Property Initialization

**🚨 MANDATORY Rules**:

```csharp
// ✅ Database-generated fields (Primary Keys, Foreign Keys)
public string Id { get; set; } = null!;
public string UserId { get; set; } = null!;

// ✅ Required non-nullable fields (user-provided data)
public string Username { get; set; } = null!;
public string Email { get; set; } = null!;

// ❌ NEVER use = string.Empty
public string Name { get; set; } = string.Empty; // WRONG!

// ✅ Optional nullable fields
public string? Description { get; set; }

// ✅ Timestamps with defaults (only if EF Core manages them)
public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
```

**Why `null!` instead of `string.Empty`**:
- `= null!` tells EF Core: "Database will provide this value, exclude from INSERT"
- `= string.Empty` tells EF Core: "Include this field in INSERT with empty string value"
- With trigger-generated IDs, using `string.Empty` causes FK constraint violations

### 3.3 Column Mapping Patterns

```csharp
// String with max length
builder.Property(e => e.Username)
    .HasColumnName("username")
    .HasMaxLength(64)
    .IsRequired();

// Nullable string
builder.Property(e => e.Description)
    .HasColumnName("description");

// Decimal with precision
builder.Property(e => e.Price)
    .HasColumnName("price")
    .HasColumnType("numeric(18,3)");

// Boolean with default
builder.Property(e => e.Active)
    .HasColumnName("active")
    .HasDefaultValue(true);

// DateTime (managed by triggers)
builder.Property(e => e.CreatedAt)
    .HasColumnName("created_at");

// JSONB column (PostgreSQL-specific)
builder.Property(e => e.MetadataJson)
    .HasColumnName("metadata")
    .HasColumnType("jsonb");
```

### 3.4 Computed Properties

**Rule**: Always ignore computed properties (properties with only getter, no setter)

```csharp
// In Entity
[NotMapped]
public string FullName => $"{FirstName} {LastName}".Trim();

[NotMapped]
public bool IsLocked => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;

// In Configuration
builder.Ignore(u => u.FullName);
builder.Ignore(u => u.IsLocked);
```

### 3.5 JSON Properties

For properties that store JSON in the database:

```csharp
// In Entity - Store as JSON string in database
[Column("old_values", TypeName = "jsonb")]
public string? OldValuesJson { get; set; }

// Computed property for application use
[NotMapped]
public Dictionary<string, object>? OldValues
{
    get => string.IsNullOrEmpty(OldValuesJson)
        ? null
        : JsonSerializer.Deserialize<Dictionary<string, object>>(OldValuesJson);
    set => OldValuesJson = value == null
        ? null
        : JsonSerializer.Serialize(value);
}

// In Configuration - Map the JSON string property, ignore the computed property
builder.Property(e => e.OldValuesJson)
    .HasColumnName("old_values")
    .HasColumnType("jsonb");

builder.Ignore(e => e.OldValues);
```

---

## 4. Entity Inheritance and Base Classes

### 4.1 Understanding Entity Inheritance

The project uses **abstract base classes** to share common properties across entities:

```csharp
// BaseEntity - Contains only primary key
public abstract class BaseEntity
{
    [Column("id")]
    [Key]
    public string Id { get; set; } = null!;
}

// BaseAuditableEntity - Extends BaseEntity with audit fields
public abstract class BaseAuditableEntity : BaseEntity
{
    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    [Column("active")]
    public bool Active { get; set; } = true;
}
```

**Benefits:**
- ✅ DRY (Don't Repeat Yourself) - No need to declare Id, CreatedAt, UpdatedAt in every entity
- ✅ Consistency - All entities have the same base structure
- ✅ Maintainability - Change base behavior in one place
- ✅ Type Safety - Compiler ensures all entities have base properties

### 4.2 Configuring Inherited Properties

**🔴 CRITICAL RULE**: Even though entities inherit properties from base classes, you **MUST configure ALL properties** in IEntityTypeConfiguration, including inherited ones.

**Why?**
1. **EF Core doesn't automatically recognize attributes from base classes** in configuration context
2. **Database-specific behavior must be explicitly configured** (triggers, defaults, precision)
3. **Different entities may need different behavior** for the same property

**Example Configuration:**
```csharp
public class Product : BaseAuditableEntity  // Inherits Id, CreatedAt, UpdatedAt, Active
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    // No need to declare Id, CreatedAt, UpdatedAt, Active here
}

public class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("product");

        // ✅ MUST configure Id even though it's inherited
        builder.Property(p => p.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // Configure entity-specific properties
        builder.Property(p => p.Code)
            .HasColumnName("code")
            .HasMaxLength(64)
            .IsRequired();

        // ✅ MUST configure CreatedAt even though it's inherited
        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        // ✅ MUST configure UpdatedAt even though it's inherited
        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedOnAddOrUpdate();

        // ✅ MUST configure Active even though it's inherited
        builder.Property(p => p.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);
    }
}
```

### 4.3 Standard Configuration Order

When configuring entities that inherit from BaseAuditableEntity:

```csharp
public void Configure(EntityTypeBuilder<{Entity}> builder)
{
    // 1. Table mapping
    builder.ToTable("table_name");

    // 2. Primary key (inherited from BaseEntity)
    builder.Property(e => e.Id)
        .HasColumnType("character varying")
        .HasColumnName("id")
        .ValueGeneratedOnAdd()
        .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

    // 3. Entity-specific required properties
    builder.Property(e => e.Code)
        .HasColumnName("code")
        .HasMaxLength(64)
        .IsRequired();

    // ... other entity-specific properties

    // 4. Audit properties (inherited from BaseAuditableEntity)
    builder.Property(e => e.Active)
        .HasColumnName("active")
        .HasDefaultValue(true);

    builder.Property(e => e.CreatedAt)
        .HasColumnName("created_at")
        .ValueGeneratedOnAddOrUpdate();

    builder.Property(e => e.UpdatedAt)
        .HasColumnName("updated_at")
        .ValueGeneratedOnAddOrUpdate();

    // 5. Relationships, Indexes, etc.
}
```

### 4.4 Entities Inheriting Only BaseEntity

Some entities inherit only `BaseEntity` (just Id) without audit fields:

```csharp
public class UserRole : BaseEntity  // Only inherits Id
{
    public string UserId { get; set; } = null!;
    public string RoleId { get; set; } = null!;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;  // Instead of CreatedAt
    public string? AssignedBy { get; set; }
    // No UpdatedAt - immutable assignment
}

public class UserRoleConfig : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_roles");

        // Configure inherited Id
        builder.Property(ur => ur.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // Configure entity-specific properties
        builder.Property(ur => ur.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        // Uses AssignedAt instead of CreatedAt
        builder.Property(ur => ur.AssignedAt)
            .HasColumnName("assigned_at");

        builder.Property(ur => ur.AssignedBy)
            .HasColumnName("assigned_by");

        // No UpdatedAt configuration - entity doesn't have it
    }
}
```

### 4.5 Data Annotations vs Fluent API

**Important Distinction:**

```csharp
// In Entity - Data Annotations (may not be recognized in inherited context)
public abstract class BaseEntity
{
    [Column("id")]  // ⚠️ EF Core may not see this in derived class context
    [Key]
    public string Id { get; set; } = null!;
}

// In Configuration - Fluent API (recommended - explicit and guaranteed)
builder.Property(e => e.Id)
    .HasColumnName("id")  // ✅ EF Core definitely sees this
    .HasColumnType("character varying");
```

**Best Practice:**
- Use **Data Annotations in Entity** for basic documentation
- Use **Fluent API in Configuration** for detailed mapping and database-specific behavior
- **Always configure inherited properties explicitly** in IEntityTypeConfiguration

## 5. Special Entity Patterns

### 5.1 Entities Without Standard Timestamps

Some entities use different field names instead of CreatedAt/UpdatedAt:

**UserRole & RolePermission**:
```csharp
// Uses AssignedAt/GrantedAt instead of CreatedAt
builder.Property(ur => ur.AssignedAt)
    .HasColumnName("assigned_at");

builder.Property(ur => ur.AssignedBy)
    .HasColumnName("assigned_by");
```

**LoginSession**:
```csharp
// Uses StartedAt, LastActivityAt instead of CreatedAt/UpdatedAt
builder.Property(ls => ls.StartedAt)
    .HasColumnName("started_at");

builder.Property(ls => ls.LastActivityAt)
    .HasColumnName("last_activity_at");
```

**LoginHistory**:
```csharp
// Uses LoginAt, LogoutAt, Successful
builder.Property(lh => lh.LoginAt)
    .HasColumnName("login_at");

builder.Property(lh => lh.LogoutAt)
    .HasColumnName("logout_at");

builder.Property(lh => lh.Successful)
    .HasColumnName("successful")
    .IsRequired();
```

### 4.2 Entities with BaseAuditableEntity

Entities inheriting from BaseAuditableEntity automatically have:
- `Id` (from BaseEntity)
- `CreatedAt`, `UpdatedAt`, `Active` (from BaseAuditableEntity)

```csharp
public class User : BaseAuditableEntity
{
    // No need to declare Id, CreatedAt, UpdatedAt, Active
    public string Username { get; set; } = null!;
    // ... other properties
}

// In Configuration - Still configure inherited properties
builder.Property(u => u.Active)
    .HasColumnName("active")
    .HasDefaultValue(true);

builder.Property(u => u.CreatedAt)
    .HasColumnName("created_at");

builder.Property(u => u.UpdatedAt)
    .HasColumnName("updated_at");
```

---

## 5. Relationship Configuration

### 5.1 One-to-Many Relationship

```csharp
// In User entity
public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

// In Configuration
builder.HasMany(u => u.UserRoles)
    .WithOne(ur => ur.User)
    .HasForeignKey(ur => ur.UserId)
    .OnDelete(DeleteBehavior.Cascade);
```

### 5.2 Many-to-Many with Junction Table

```csharp
// UserRole is a junction table between User and Role
builder.HasOne(ur => ur.User)
    .WithMany(u => u.UserRoles)
    .HasForeignKey(ur => ur.UserId)
    .OnDelete(DeleteBehavior.Cascade);

builder.HasOne(ur => ur.Role)
    .WithMany(r => r.UserRoles)
    .HasForeignKey(ur => ur.RoleId)
    .OnDelete(DeleteBehavior.Cascade);

// Composite unique index
builder.HasIndex(ur => new { ur.UserId, ur.RoleId }).IsUnique();
```

### 5.3 Optional Relationship

```csharp
builder.HasOne(e => e.OptionalRelation)
    .WithMany()
    .HasForeignKey(e => e.OptionalRelationId)
    .OnDelete(DeleteBehavior.SetNull);
```

---

## 6. Index Configuration

### 6.1 Unique Index

```csharp
builder.HasIndex(u => u.Username).IsUnique();
builder.HasIndex(u => u.Email).IsUnique();
```

### 6.2 Composite Unique Index

```csharp
builder.HasIndex(sp => new { sp.SupplierId, sp.ProductId, sp.UomId, sp.EffectiveFrom })
    .IsUnique();
```

### 6.3 Regular Index

```csharp
builder.HasIndex(u => u.Active);
builder.HasIndex(al => al.CreatedAt);
builder.HasIndex(s => s.Rating);
```

---

## 7. Common Errors and Solutions

### 7.1 Error: "Property does not have a setter"

**Cause**: Configuration tries to map a computed property (read-only property)

```csharp
// ❌ WRONG - FullName is computed
builder.Property(u => u.FullName)
    .HasColumnName("full_name");

// ✅ CORRECT - Ignore computed properties
builder.Ignore(u => u.FullName);
```

### 7.2 Error: "Dictionary<string, object> could not be mapped"

**Cause**: Configuration tries to map a complex type that EF Core doesn't support

```csharp
// ❌ WRONG - Dictionary is not supported
builder.Property(al => al.OldValues)
    .HasColumnName("old_values");

// ✅ CORRECT - Map the JSON string property
builder.Property(al => al.OldValuesJson)
    .HasColumnName("old_values")
    .HasColumnType("jsonb");

builder.Ignore(al => al.OldValues);
```

### 7.3 Error: "Primary key property 'Id' is null"

**Cause**: Missing ValueGeneratedOnAdd configuration

```csharp
// ❌ WRONG - EF Core doesn't know ID is database-generated
builder.Property(e => e.Id)
    .HasColumnName("id");

// ✅ CORRECT - Tell EF Core to exclude ID from INSERT
builder.Property(e => e.Id)
    .HasColumnType("character varying")
    .HasColumnName("id")
    .ValueGeneratedOnAdd()
    .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
```

### 7.4 Error: "Null value in column violates not-null constraint"

**Cause**: Missing required field in INSERT or using `= string.Empty` for database-generated fields

```csharp
// ❌ WRONG - Forces empty string in INSERT
public string UserId { get; set; } = string.Empty;

// ✅ CORRECT - Tells EF Core this will be provided by database
public string UserId { get; set; } = null!;
```

---

## 8. Migration Workflow

### 8.1 Creating New Configuration

When adding a new entity:

1. **Create Entity Class** in `PCF.Domain/Entities/{Domain}/`
2. **Create Configuration Class** in `PCF.Infrastructure/Data/Configurations/{Domain}/`
3. **Add DbSet** to PCFDbContext.cs
4. **Run Migration** (if needed)

### 8.2 Verification Checklist

Before committing configuration changes:

- [ ] All properties match database column names exactly
- [ ] All required properties have `.IsRequired()`
- [ ] All string properties have `.HasMaxLength()` if database has limit
- [ ] Primary key has ValueGeneratedOnAdd + SetBeforeSaveBehavior(Ignore)
- [ ] All computed properties are ignored with `.Ignore()`
- [ ] All relationships are configured with proper delete behavior
- [ ] All unique constraints have indexes
- [ ] Build succeeds without errors
- [ ] Application starts and connects to database successfully

---

## 9. Best Practices

### 9.1 DO

✅ Keep DbContext file minimal (only DbSet declarations)
✅ Use IEntityTypeConfiguration<T> pattern for all entities
✅ Organize configurations by domain (Auth/, Master/, etc.)
✅ Use `= null!` for database-generated and required fields
✅ Explicitly configure all properties (don't rely on conventions)
✅ Match entity property names to database column names exactly
✅ Use `ApplyConfigurationsFromAssembly()` for auto-discovery
✅ Ignore all computed properties
✅ Test configuration changes by running the application

### 9.2 DON'T

❌ Don't configure entities inline in OnModelCreating
❌ Don't use `= string.Empty` for entity properties
❌ Don't manually set primary key values
❌ Don't include default values in INSERT statements
❌ Don't forget to configure indexes for frequently queried columns
❌ Don't map computed properties (properties without setters)
❌ Don't map complex types directly (use JSON serialization)
❌ Don't use long configuration file names (Config not Configuration)

---

## 10. PostgreSQL-Specific Features

### 10.1 JSONB Columns

```csharp
builder.Property(e => e.MetadataJson)
    .HasColumnName("metadata")
    .HasColumnType("jsonb");
```

### 10.2 Array Columns

```csharp
builder.Property(e => e.Tags)
    .HasColumnName("tags")
    .HasColumnType("text[]");
```

### 10.3 Numeric Precision

```csharp
builder.Property(e => e.Price)
    .HasColumnName("price")
    .HasColumnType("numeric(18,3)"); // 18 digits total, 3 decimal places
```

---

## 11. Testing Configuration

### 11.1 Build Test

```bash
dotnet build
# Should succeed with 0 errors
```

### 11.2 Runtime Test

```bash
dotnet run --urls="http://localhost:5101"
# Should display:
# - Database migration completed successfully
# - Now listening on: http://localhost:5101
```

### 11.3 API Test

```bash
# Test health check
curl http://localhost:5101/healthstatus

# Test entity endpoints
curl http://localhost:5101/api/uoms
curl http://localhost:5101/api/products
```

---

## 12. Refactoring History

### 12.1 ProcureFreshDbContext → PCFDbContext (2025-10-28)

**Changes**:
- Renamed DbContext from ProcureFreshDbContext to PCFDbContext
- Reduced main DbContext file from 494 lines to ~50 lines
- Created 14 separate configuration files (10 Auth + 4 Master)
- Changed naming convention from "Configuration" to "Config"
- Organized configurations into domain folders (Auth/, Master/)
- Fixed entity property mappings to match database schema exactly
- Added proper handling for computed properties
- Added proper handling for JSON columns

**Files Changed**: 10 files (global rename)
**Files Created**: 14 configuration files
**Files Deleted**: 1 (old ProcureFreshDbContext.cs)

**Result**: ✅ Build successful, API working correctly

---

## References

- [Entity Framework Core Documentation](https://learn.microsoft.com/en-us/ef/core/)
- [IEntityTypeConfiguration](https://learn.microsoft.com/en-us/ef/core/modeling/entity-types#entity-type-configuration)
- [Npgsql Entity Framework Core Provider](https://www.npgsql.org/efcore/)
- PCF Project: `/Users/notactics/Project/pcf/backend/`

---

**Last Updated**: 2025-10-28
**Maintained By**: Development Team
**Review Cycle**: Update when adding new entities or changing patterns
