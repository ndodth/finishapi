using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// สิทธิ์เฉพาะบุคคล (Override Role Permissions)
/// </summary>
[Table("user_permissions")]
public class UserPermission : IEntityTypeConfiguration<UserPermission>
{
    [Column("id")]
    [Key]
    public string Id { get; set; } = null!;

    [Column("user_id")]
    [Required]
    public string UserId { get; set; } = null!;

    [Column("permission_id")]
    [Required]
    public string PermissionId { get; set; } = null!;

    [Column("granted")]
    public bool Granted { get; set; } = true;

    [Column("granted_at")]
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    [Column("granted_by")]
    public string? GrantedBy { get; set; }

    [Column("expires_at")]
    public DateTime? ExpiresAt { get; set; }

    // Navigation Properties
    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(PermissionId))]
    public virtual Permission Permission { get; set; } = null!;

    // Computed Property
    [NotMapped]
    public bool IsExpired => ExpiresAt.HasValue && ExpiresAt.Value <= DateTime.UtcNow;

    [NotMapped]
    public bool IsActive => Granted && !IsExpired;

    public void Configure(EntityTypeBuilder<UserPermission> builder)
    {
        builder.Property(up => up.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(up => up.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(up => up.PermissionId)
            .HasColumnName("permission_id")
            .IsRequired();

        builder.Property(up => up.Granted)
            .HasColumnName("granted")
            .HasDefaultValue(true);

        builder.Property(up => up.GrantedAt)
            .HasColumnName("granted_at");

        builder.Property(up => up.GrantedBy)
            .HasColumnName("granted_by");

        builder.Property(up => up.ExpiresAt)
            .HasColumnName("expires_at");

        // Ignore computed properties
        builder.Ignore(p => p.IsExpired);
        builder.Ignore(p => p.IsActive);

        builder.HasOne(up => up.User)
            .WithMany(u => u.UserPermissions)
            .HasForeignKey(up => up.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(up => up.Permission)
            .WithMany(p => p.UserPermissions)
            .HasForeignKey(up => up.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(up => new { up.UserId, up.PermissionId }).IsUnique();
    }
}