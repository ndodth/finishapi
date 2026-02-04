using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// บทบาทในระบบ
/// </summary>
[Table("roles")]
public class Role : BaseAuditableEntity, IEntityTypeConfiguration<Role>
{
    [Column("name")] 
    public MultiLangString Name { get; set; } = null!;

    [Column("display_name")]
    [Required]
    public MultiLangString DisplayName { get; set; }  = null!;

    [Column("description")]
    [MaxLength(256)]
    public string? Description { get; set; }

    [Column("system_role")]
    public bool SystemRole { get; set; } = false;

    // Navigation Properties
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        // --- From BaseEntityConfig ---
        builder.Property(e => e.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // --- From BaseAuditableEntityConfig ---
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedOnAddOrUpdate();
        
        builder.Property(e => e.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        // --- From RoleConfig ---
        builder.Property(r => r.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");

        builder.Property(r => r.DisplayName)
            .HasColumnName("display_name")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(r => r.Description)
            .HasColumnName("description")
            .HasMaxLength(256);

        builder.Property(r => r.SystemRole)
            .HasColumnName("system_role")
            .HasDefaultValue(false);

        builder.HasMany(r => r.UserRoles)
            .WithOne(ur => ur.Role)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(r => r.RolePermissions)
            .WithOne(rp => rp.Role)
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        // builder.HasIndex(r => r.Name).IsUnique();
    }
}