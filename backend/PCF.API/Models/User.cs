using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ผู้ใช้งานในระบบ
/// </summary>
[Table("users")]
public class User : BaseAuditableEntity, IEntityTypeConfiguration<User>
{
    [Column("username")]
    [MaxLength(64)]
    [Required]
    public string Username { get; set; }  = null!;

    [Column("email")]
    [MaxLength(256)]
    [Required]
    public string Email { get; set; }  = null!;

    [Column("password_hash")]
    [MaxLength(256)]
    [Required]
    public string PasswordHash { get; set; }  = null!;

    [Column("first_name")]
    [MaxLength(128)]
    public string? FirstName { get; set; }

    [Column("last_name")]
    [MaxLength(128)]
    public string? LastName { get; set; }

    [Column("phone")]
    [MaxLength(20)]
    public string? Phone { get; set; }

    [Column("email_verified")]
    public bool EmailVerified { get; set; } = false;

    [Column("email_verification_token")]
    [MaxLength(256)]
    public string? EmailVerificationToken { get; set; }

    [Column("email_verification_expires_at")]
    public DateTime? EmailVerificationExpiresAt { get; set; }

    [Column("password_reset_token")]
    [MaxLength(256)]
    public string? PasswordResetToken { get; set; }

    [Column("password_reset_expires_at")]
    public DateTime? PasswordResetExpiresAt { get; set; }

    [Column("last_login_at")]
    public DateTime? LastLoginAt { get; set; }

    [Column("failed_login_attempts")]
    public int FailedLoginAttempts { get; set; } = 0;

    [Column("locked_until")]
    public DateTime? LockedUntil { get; set; }

    [Column("theme_preference")]
    [MaxLength(32)]
    public string ThemePreference { get; set; } = "gojo";

    // Navigation Properties
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public virtual ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public virtual ICollection<LoginSession> LoginSessions { get; set; } = new List<LoginSession>();
    public virtual ICollection<LoginHistory> LoginHistories { get; set; } = new List<LoginHistory>();
    public virtual ICollection<UserProductionLine> UserProductionLines { get; set; } = new List<UserProductionLine>();

    // Computed Properties
    [NotMapped]
    public bool IsLocked => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
    
    public void Configure(EntityTypeBuilder<User> builder)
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

        // --- From UserConfig ---
        builder.Property(u => u.Username)
            .HasColumnName("username")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(u => u.Email)
            .HasColumnName("email")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(u => u.PasswordHash)
            .HasColumnName("password_hash")
            .IsRequired();

        builder.Property(u => u.FirstName)
            .HasColumnName("first_name")
            .HasMaxLength(128);

        builder.Property(u => u.LastName)
            .HasColumnName("last_name")
            .HasMaxLength(128);

        builder.Property(u => u.Phone)
            .HasColumnName("phone")
            .HasMaxLength(20);

        builder.Property(u => u.EmailVerified)
            .HasColumnName("email_verified")
            .HasDefaultValue(false);

        builder.Property(u => u.EmailVerificationToken)
            .HasColumnName("email_verification_token")
            .HasMaxLength(256);

        builder.Property(u => u.EmailVerificationExpiresAt)
            .HasColumnName("email_verification_expires_at");

        builder.Property(u => u.PasswordResetToken)
            .HasColumnName("password_reset_token")
            .HasMaxLength(256);

        builder.Property(u => u.PasswordResetExpiresAt)
            .HasColumnName("password_reset_expires_at");

        builder.Property(u => u.LastLoginAt)
            .HasColumnName("last_login_at");

        builder.Property(u => u.FailedLoginAttempts)
            .HasColumnName("failed_login_attempts")
            .HasDefaultValue(0);

        builder.Property(u => u.LockedUntil)
            .HasColumnName("locked_until");

        builder.Property(u => u.ThemePreference)
            .HasColumnName("theme_preference")
            .HasMaxLength(32)
            .HasDefaultValue("gojo");

        // Ignore computed properties
        builder.Ignore(u => u.FullName);
        builder.Ignore(u => u.IsLocked);

        builder.HasMany(u => u.UserRoles)
            .WithOne(ur => ur.User)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.UserPermissions)
            .WithOne(up => up.User)
            .HasForeignKey(up => up.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.RefreshTokens)
            .WithOne(rt => rt.User)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.LoginSessions)
            .WithOne(ls => ls.User)
            .HasForeignKey(ls => ls.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.LoginHistories)
            .WithOne(lh => lh.User)
            .HasForeignKey(lh => lh.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(u => u.Username).IsUnique();
        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.Active);
    }
}