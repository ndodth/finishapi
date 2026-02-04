using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// JWT Refresh Tokens พร้อม Token Rotation
/// </summary>
[Table("refresh_tokens")]
public class RefreshToken : BaseTimestampEntity, IExpirable, IRevocable, IEntityTypeConfiguration<RefreshToken>
{
    [Column("user_id")]
    [Required]
    public string UserId { get; set; } = null!;

    [Column("token")]
    [MaxLength(512)]
    [Required]
    public string Token { get; set; } = null!;

    // IExpirable implementation
    public DateTime ExpiresAt { get; set; }
    [NotMapped]
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    // IRevocable implementation
    public DateTime? RevokedAt { get; set; }
    [MaxLength(45)]
    public string? RevokedByIp { get; set; }
    [NotMapped]
    public bool IsRevoked => RevokedAt != null;

    [Column("created_by_ip")]
    [MaxLength(45)]
    public string? CreatedByIp { get; set; }

    [Column("replaced_by_token")]
    [MaxLength(512)]
    public string? ReplacedByToken { get; set; }

    [Column("device_info")]
    public string? DeviceInfo { get; set; }

    // Navigation Properties
    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    public virtual ICollection<LoginSession> LoginSessions { get; set; } = new List<LoginSession>();

    // Computed Properties
    [NotMapped]
    public bool IsActive => !IsRevoked && !IsExpired;

    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(rt => rt.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(rt => rt.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(rt => rt.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(rt => rt.Token)
            .HasColumnName("token")
            .IsRequired();

        builder.Property(rt => rt.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired();

        builder.Property(rt => rt.RevokedAt)
            .HasColumnName("revoked_at");

        builder.Property(rt => rt.RevokedByIp)
            .HasColumnName("revoked_by_ip")
            .HasMaxLength(45);

        builder.Ignore(rt => rt.UpdatedAt);
        builder.Ignore(rt => rt.IsExpired);
        builder.Ignore(rt => rt.IsRevoked);
        builder.Ignore(rt => rt.IsActive);

        builder.HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(rt => rt.Token).IsUnique();
        builder.HasIndex(rt => rt.UserId);
    }
}