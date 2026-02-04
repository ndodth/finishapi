using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// Login Sessions - ติดตาม active sessions จากการ login
/// </summary>
[Table("login_sessions")]
public class LoginSession : BaseEntity, IAuditTrail, IExpirable, IEntityTypeConfiguration<LoginSession>
{
    [Column("user_id")]
    [MaxLength(64)]
    public required string UserId { get; set; }

    [Column("session_token")]
    [MaxLength(512)]
    [Required]
    public string SessionToken { get; set; }  = null!;

    [Column("refresh_token_id")]
    [MaxLength(64)]
    public string? RefreshTokenId { get; set; }

    // IAuditTrail implementation
    [MaxLength(45)]
    public string? IpAddress { get; set; }
    [MaxLength(64)]
    public string? UserAgent { get; set; }
    [MaxLength(64)]
    public string? DeviceInfo { get; set; }

    [Column("started_at")]
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    [Column("last_activity_at")]
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    // IExpirable implementation
    public DateTime ExpiresAt { get; set; }
    [NotMapped]
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    [Column("active")]
    public bool Active { get; set; } = true;

    // Navigation Properties
    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(RefreshTokenId))]
    public virtual RefreshToken? RefreshToken { get; set; }

    // Computed Properties
    [NotMapped]
    public TimeSpan SessionDuration => DateTime.UtcNow - StartedAt;

    [NotMapped]
    public TimeSpan IdleDuration => DateTime.UtcNow - LastActivityAt;

    public void Configure(EntityTypeBuilder<LoginSession> builder)
    {
        builder.Property(ls => ls.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(ls => ls.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(ls => ls.SessionToken)
            .HasColumnName("session_token")
            .IsRequired();

        builder.Property(ls => ls.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(45);

        builder.Property(ls => ls.UserAgent)
            .HasColumnName("user_agent");

        builder.Property(ls => ls.DeviceInfo)
            .HasColumnName("device_info");

        builder.Property(ls => ls.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        builder.Property(ls => ls.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired();

        builder.Property(ls => ls.StartedAt)
            .HasColumnName("started_at");

        builder.Property(ls => ls.LastActivityAt)
            .HasColumnName("last_activity_at");

        builder.Property(ls => ls.RefreshTokenId)
            .HasColumnName("refresh_token_id");

        // Ignore computed properties
        builder.Ignore(p => p.IsExpired);
        builder.Ignore(p => p.SessionDuration);
        builder.Ignore(p => p.IdleDuration);

        builder.HasOne(ls => ls.User)
            .WithMany(u => u.LoginSessions)
            .HasForeignKey(ls => ls.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(ls => ls.SessionToken).IsUnique();
        builder.HasIndex(ls => ls.UserId);
        builder.HasIndex(ls => ls.Active);
    }
}