using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// สิทธิ์การเข้าถึงระบบ
/// </summary>
[Table("permissions")]
public class Permission : BaseTimestampEntity, IEntityTypeConfiguration<Permission>
{
    [Column("resource")]
    [MaxLength(64)]
    [Required]
    public string Resource { get; set; }  = null!;

    [Column("action")]
    [MaxLength(64)] // Adjusted from 32 to match explicit config
    [Required]
    public string Action { get; set; }  = null!;

    [Column("active")]
    public bool Active { get; set; } = true;

    [Column("description")]
    public MultiLangString? Description { get; set; }
    // Navigation Properties
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    public virtual ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();

    // Computed Property
    [NotMapped]
    public string Name => $"{Resource}.{Action}";

    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        // --- From BaseEntityConfig ---
        builder.Property(e => e.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // --- From BaseTimestampEntityConfig ---
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        // --- From PermissionConfig ---
        builder.Property(p => p.Resource)
            .HasColumnName("resource")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(p => p.Action)
            .HasColumnName("action")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(p => p.Description)
            .HasColumnName("description")
            .HasColumnType("jsonb");

        // Ignore computed property
        builder.Ignore(p => p.Name);

        // Ignore timestamp inherited from BaseTimestampEntity as per design
        builder.Ignore(p => p.UpdatedAt);

        builder.HasMany(p => p.RolePermissions)
            .WithOne(rp => rp.Permission)
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.UserPermissions)
            .WithOne(up => up.Permission)
            .HasForeignKey(up => up.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.Resource, p.Action }).IsUnique();
    }
}