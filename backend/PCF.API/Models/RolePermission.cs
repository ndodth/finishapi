using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ความสัมพันธ์ระหว่าง Role และ Permission (Many-to-Many)
/// </summary>
[Table("role_permissions")]
public class RolePermission : IEntityTypeConfiguration<RolePermission>
{
    [Column("id")]
    [Key]
    public string Id { get; set; } = null!;

    [Column("role_id")]
    [Required]
    public string RoleId { get; set; } = null!;

    [Column("permission_id")]
    [Required]
    public string PermissionId { get; set; } = null!;

    [Column("granted_at")]
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    [Column("granted_by")]
    public string? GrantedBy { get; set; }

    // Navigation Properties
    [ForeignKey(nameof(RoleId))]
    public virtual Role Role { get; set; } = null!;

    [ForeignKey(nameof(PermissionId))]
    public virtual Permission Permission { get; set; } = null!;

    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.Property(rp => rp.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(rp => rp.RoleId)
            .HasColumnName("role_id")
            .IsRequired();

        builder.Property(rp => rp.PermissionId)
            .HasColumnName("permission_id")
            .IsRequired();

        builder.Property(rp => rp.GrantedAt)
            .HasColumnName("granted_at");

        builder.Property(rp => rp.GrantedBy)
            .HasColumnName("granted_by");

        builder.HasOne(rp => rp.Role)
            .WithMany(r => r.RolePermissions)
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(rp => new { rp.RoleId, rp.PermissionId }).IsUnique();
    }
}