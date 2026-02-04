# Entity Framework Configuration Approaches Comparison

## Overview

This document compares three approaches to Entity Framework configuration and explains why IEntityTypeConfiguration (Fluent API) is the recommended approach.

---

## Approach 1: Data Annotations Only ❌ (Not Recommended)

### Entity Example:
```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCF.Domain.Entities.Master;

[Table("product")]
public class Product
{
    [Key]
    [Column("id")]
    [MaxLength(64)]
    public string Id { get; set; } = null!;

    [Column("code")]
    [MaxLength(64)]
    [Required]
    public string Code { get; set; } = null!;

    [Column("name")]
    [MaxLength(256)]
    [Required]
    public string Name { get; set; } = null!;

    [Column("base_uom_id")]
    [Required]
    public string BaseUomId { get; set; } = null!;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    [Column("active")]
    public bool Active { get; set; } = true;

    // Relationships
    [ForeignKey("BaseUomId")]
    public virtual UOM BaseUOM { get; set; } = null!;
}
```

### DbContext:
```csharp
public class PCFDbContext : DbContext
{
    public DbSet<Product> Products { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // No configuration needed - relies on attributes
        base.OnModelCreating(modelBuilder);
    }
}
```

### ❌ Problems:

1. **Domain Layer污染** - Entity classes contain infrastructure concerns
2. **Limited Control** - Cannot specify:
   - `ValueGeneratedOnAdd()` behavior
   - `SetBeforeSaveBehavior(PropertySaveBehavior.Ignore)`
   - `HasColumnType("character varying")`
   - Complex index configurations
   - Database-specific features (JSONB, arrays, etc.)
3. **Hard to Test** - Entities depend on EF Core attributes
4. **Violation of Clean Architecture** - Domain depends on Infrastructure
5. **Less Flexible** - Cannot easily override configurations
6. **Inheritance Issues** - Attributes in base classes may not be recognized properly

---

## Approach 2: Mixed (Data Annotations + Fluent API) ⚠️ (Current Approach)

### Entity Example:
```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PCF.Domain.Common;

namespace PCF.Domain.Entities.Inventory;

[Table("product")]
public class Product : BaseAuditableEntity
{
    [Column("code")]
    public string Code { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("base_uom_id")]
    public string BaseUomId { get; set; } = null!;

    public virtual Master.UOM BaseUOM { get; set; } = null!;
}
```

### Configuration:
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.Domain.Entities.Inventory;

namespace PCF.Infrastructure.Data.Configurations.Master;

public class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("product");

        builder.Property(p => p.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(p => p.Code)
            .HasColumnName("code")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(p => p.Name)
            .HasColumnName("name")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(p => p.BaseUomId)
            .HasColumnName("base_uom_id")
            .IsRequired();

        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedOnAddOrUpdate();

        builder.HasOne(p => p.BaseUOM)
            .WithMany()
            .HasForeignKey(p => p.BaseUomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.Code).IsUnique();
    }
}
```

### ⚠️ Issues:

1. **Duplication** - Column names specified in both places
2. **Confusion** - Which one is the source of truth?
3. **Still Pollutes Domain** - Entity still depends on EF Core
4. **Maintenance Overhead** - Need to update both places
5. **Override Behavior** - Fluent API overrides attributes, so attributes become misleading

### ✅ Advantages:

1. **Documentation** - Attributes provide quick reference in Entity
2. **Tooling Support** - Some tools read attributes
3. **Migration Path** - Easier to migrate from attributes-only approach

---

## Approach 3: IEntityTypeConfiguration Only ✅ (Recommended)

### Clean Entity Example:
```csharp
using PCF.Domain.Common;

namespace PCF.Domain.Entities.Inventory;

/// <summary>
/// Product entity - represents a product in the system
/// Mapped to 'product' table
/// </summary>
public class Product : BaseAuditableEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string? SkuCode { get; set; }
    public string? BarCode { get; set; }
    public string BaseUomId { get; set; } = null!;

    // Navigation properties
    public virtual Master.UOM BaseUOM { get; set; } = null!;
    public virtual ICollection<ProductUOM> ProductUOMs { get; set; } = new List<ProductUOM>();
    public virtual ICollection<Orders.SalesOrderLine> SalesOrderLines { get; set; } = new List<Orders.SalesOrderLine>();
}
```

### Configuration (Same as Approach 2):
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.Domain.Entities.Inventory;

namespace PCF.Infrastructure.Data.Configurations.Master;

public class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("product");

        // Primary key
        builder.Property(p => p.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // Properties
        builder.Property(p => p.Code)
            .HasColumnName("code")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(p => p.Name)
            .HasColumnName("name")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(p => p.Description)
            .HasColumnName("description");

        builder.Property(p => p.SkuCode)
            .HasColumnName("sku_code")
            .HasMaxLength(64);

        builder.Property(p => p.BarCode)
            .HasColumnName("bar_code")
            .HasMaxLength(64);

        builder.Property(p => p.BaseUomId)
            .HasColumnName("base_uom_id")
            .IsRequired();

        // Audit properties
        builder.Property(p => p.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedOnAddOrUpdate();

        // Relationships
        builder.HasOne(p => p.BaseUOM)
            .WithMany()
            .HasForeignKey(p => p.BaseUomId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(p => p.Code).IsUnique();
        builder.HasIndex(p => p.BaseUomId);
    }
}
```

### ✅ Advantages:

1. **Clean Domain Layer** - No infrastructure dependencies
2. **Single Source of Truth** - All configuration in one place
3. **Full Control** - Access to all EF Core features
4. **Separation of Concerns** - Domain doesn't know about database
5. **Easier Testing** - Can test entities without EF Core
6. **Better Architecture** - Follows Clean Architecture principles
7. **Centralized Configuration** - All mapping logic in Infrastructure layer
8. **Easier Maintenance** - Update configuration without touching entities
9. **No Duplication** - Column names specified once
10. **Database-Specific Features** - Full access to PostgreSQL features

### ⚠️ Considerations:

1. **More Code** - Need to configure everything explicitly
2. **No Quick Reference** - Must look at configuration to see mappings
3. **Learning Curve** - Need to know Fluent API

### 💡 Solutions to Considerations:

1. **Use XML Documentation** - Document table and column names in entity
2. **Consistent Naming** - Use naming conventions to reduce configuration
3. **Configuration Templates** - Use standard patterns for common scenarios

---

## Comparison Table

| Feature | Data Annotations Only | Mixed Approach | Fluent API Only |
|---------|----------------------|----------------|-----------------|
| Clean Domain | ❌ No | ⚠️ Partial | ✅ Yes |
| Separation of Concerns | ❌ No | ⚠️ Partial | ✅ Yes |
| Full EF Core Features | ❌ Limited | ✅ Yes | ✅ Yes |
| Single Source of Truth | ⚠️ Yes but limited | ❌ No | ✅ Yes |
| Clean Architecture | ❌ Violates | ⚠️ Partial | ✅ Follows |
| Easy to Test | ❌ Harder | ⚠️ Moderate | ✅ Easier |
| Maintainability | ⚠️ Moderate | ❌ Lower | ✅ Higher |
| Code in Entity | ❌ Cluttered | ⚠️ Moderate | ✅ Clean |
| Documentation | ⚠️ In attributes | ⚠️ Mixed | 💡 Use XML docs |
| Database-Specific | ❌ Limited | ✅ Yes | ✅ Yes |
| Override Flexibility | ❌ No | ⚠️ Confusing | ✅ Easy |

---

## Migration Strategy: From Mixed to Fluent API Only

If you want to move from the current mixed approach to Fluent API only:

### Step 1: Ensure All Configuration Exists in Fluent API

Verify that every Data Annotation has a corresponding Fluent API configuration.

### Step 2: Remove Data Annotations Gradually

Start with one entity to test:

```csharp
// Before
[Table("product")]
public class Product : BaseAuditableEntity
{
    [Column("code")]
    public string Code { get; set; } = null!;
}

// After
/// <summary>
/// Product entity
/// Database table: product
/// </summary>
public class Product : BaseAuditableEntity
{
    /// <summary>
    /// Product code (unique identifier)
    /// Column: code, Max Length: 64, Required
    /// </summary>
    public string Code { get; set; } = null!;
}
```

### Step 3: Update Base Classes

Remove attributes from BaseEntity and BaseAuditableEntity:

```csharp
// Before
public abstract class BaseEntity
{
    [Column("id")]
    [Key]
    public string Id { get; set; } = null!;
}

// After
/// <summary>
/// Base class for all entities
/// All entities have an Id column (primary key, database-generated)
/// </summary>
public abstract class BaseEntity
{
    public string Id { get; set; } = null!;
}
```

### Step 4: Verify Build and Runtime

```bash
# Build
dotnet build

# Run
dotnet run --urls="http://localhost:5101"

# Test
curl http://localhost:5101/api/products
```

### Step 5: Update Documentation

Update ENTITY_FRAMEWORK_CONFIGURATION.md to reflect the new approach.

---

## Recommendation for PCF Project

### ✅ Recommended: Move to Fluent API Only

**Why:**
1. **Clean Architecture** - Domain layer should not depend on Infrastructure
2. **Already Using Fluent API** - Configuration already exists
3. **Better Maintainability** - Single source of truth
4. **PostgreSQL Features** - Full control over database-specific features

**Migration Path:**
1. ✅ Keep current Fluent API configurations (already done)
2. ⚠️ Remove Data Annotations gradually (optional but recommended)
3. ✅ Use XML documentation for entity documentation
4. ✅ Update coding standards to use Fluent API only

### Alternative: Keep Mixed Approach (Current)

If you prefer to keep the current approach:

**Justification:**
- Data Annotations serve as quick documentation
- Fluent API is still the source of truth
- No immediate need to change

**Guidelines:**
- ✅ Always override with Fluent API
- ✅ Consider Data Annotations as documentation only
- ✅ Don't rely on Data Annotations for behavior

---

## Example: BaseEntity Configuration Template

For consistent configuration across all entities:

```csharp
public abstract class BaseEntityConfig<TEntity> : IEntityTypeConfiguration<TEntity>
    where TEntity : BaseEntity
{
    public virtual void Configure(EntityTypeBuilder<TEntity> builder)
    {
        // Always configure Id the same way
        builder.Property(e => e.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
    }
}

public abstract class BaseAuditableEntityConfig<TEntity> : BaseEntityConfig<TEntity>
    where TEntity : BaseAuditableEntity
{
    public override void Configure(EntityTypeBuilder<TEntity> builder)
    {
        base.Configure(builder);

        // Always configure audit fields the same way
        builder.Property(e => e.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedOnAddOrUpdate();
    }
}

// Usage
public class ProductConfig : BaseAuditableEntityConfig<Product>
{
    public override void Configure(EntityTypeBuilder<Product> builder)
    {
        base.Configure(builder); // Configures Id, Active, CreatedAt, UpdatedAt

        builder.ToTable("product");

        // Only configure entity-specific properties
        builder.Property(p => p.Code)
            .HasColumnName("code")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(p => p.Name)
            .HasColumnName("name")
            .HasMaxLength(256)
            .IsRequired();

        // ... other configurations
    }
}
```

**Benefits:**
- ✅ Eliminates duplication for base properties
- ✅ Ensures consistency across all entities
- ✅ Easier to maintain base configuration
- ✅ Less code in each entity configuration

---

## Conclusion

**For New Entities:**
- ✅ Use **Fluent API Only** (IEntityTypeConfiguration)
- ✅ No Data Annotations in Entity classes
- ✅ Use XML documentation for entity/property documentation
- ✅ Consider base configuration classes to reduce duplication

**For Existing Entities:**
- ⚠️ Current mixed approach works but is not ideal
- 💡 Consider gradual migration to Fluent API only
- ✅ Always ensure Fluent API is the source of truth

**Best Practice:**
- Use **IEntityTypeConfiguration<T>** as the single source of truth
- Keep Domain layer clean and free from infrastructure concerns
- Follow Clean Architecture principles
- Use base configuration classes for common patterns

---

**Last Updated**: 2025-10-28
**Maintained By**: Development Team
**Review Cycle**: Update when changing configuration strategy
