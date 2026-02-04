using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ประวัติการเข้าสู่ระบบ (สำเร็จและไม่สำเร็จ)
/// </summary>
[Table("login_history")]
public class LoginHistory : BaseEntity, IUserTracking, IAuditTrail, IEntityTypeConfiguration<LoginHistory>
{
    // IUserTracking implementation
    [MaxLength(64)]
    public string? UserId { get; set; }
    [MaxLength(64)]
    public string? Username { get; set; }

    // IAuditTrail implementation
    [MaxLength(45)]
    public string? IpAddress { get; set; }
    [MaxLength(64)]
    public string? UserAgent { get; set; }
    [MaxLength(100)]
    public string? DeviceInfo { get; set; }

    [Column("login_at")]
    public DateTime LoginAt { get; set; } = DateTime.UtcNow;

    [Column("logout_at")]
    public DateTime? LogoutAt { get; set; }

    [Column("successful")]
    public bool Successful { get; set; } = true;

    [Column("failure_reason")]
    [MaxLength(256)]
    public string? FailureReason { get; set; }

    [Column("session_token")]
    [MaxLength(512)]
    public string? SessionToken { get; set; }

    // Navigation Properties
    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }

    // Computed Properties
    [NotMapped]
    public TimeSpan? SessionDuration => LogoutAt.HasValue ? LogoutAt.Value - LoginAt : null;

    [NotMapped]
    public bool IsActive => Successful && !LogoutAt.HasValue;

    public void Configure(EntityTypeBuilder<LoginHistory> builder)
    {
        builder.Property(lh => lh.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(lh => lh.UserId)
            .HasColumnName("user_id");

        builder.Property(lh => lh.Username)
            .HasColumnName("username")
            .HasMaxLength(64);

        builder.Property(lh => lh.LoginAt)
            .HasColumnName("login_at")
            .IsRequired();

        builder.Property(lh => lh.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(45);

        builder.Property(lh => lh.UserAgent)
            .HasColumnName("user_agent");

        builder.Property(lh => lh.DeviceInfo)
            .HasColumnName("device_info");

        builder.Property(lh => lh.Successful)
            .HasColumnName("successful")
            .IsRequired();

        builder.Property(lh => lh.FailureReason)
            .HasColumnName("failure_reason");

        builder.Property(lh => lh.LoginAt)
            .HasColumnName("login_at");

        builder.Property(lh => lh.LogoutAt)
            .HasColumnName("logout_at");

        builder.Property(lh => lh.SessionToken)
            .HasColumnName("session_token");

        // Ignore computed properties
        builder.Ignore(p => p.SessionDuration);
        builder.Ignore(p => p.IsActive);

        builder.HasOne(lh => lh.User)
            .WithMany(u => u.LoginHistories)
            .HasForeignKey(lh => lh.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(lh => lh.UserId);
        builder.HasIndex(lh => lh.LoginAt);
    }
}