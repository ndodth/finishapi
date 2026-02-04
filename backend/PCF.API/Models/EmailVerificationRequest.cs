using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// เก็บข้อมูลการยืนยันอีเมลแต่ละครั้ง
/// </summary>
public class EmailVerificationRequest : IEntityTypeConfiguration<EmailVerificationRequest>
{
    public string Id { get; set; } = null!;

    public string UserId { get; set; } = null!;

    public string Token { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;

    public void Configure(EntityTypeBuilder<EmailVerificationRequest> builder)
    {
        builder.HasKey(e => e.Id).HasName("pk_email_verification_requests");

        builder.ToTable("email_verification_requests");

        builder.HasIndex(e => e.Token, "email_verification_requests_token_key")
            .IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");

        builder.Property(e => e.UserId)
            .HasMaxLength(64)
            .HasColumnName("user_id");

        builder.Property(e => e.Token)
            .HasMaxLength(256)
            .HasColumnName("token");

        builder.Property(e => e.ExpiresAt)
            .HasColumnName("expires_at");

        builder.Property(e => e.VerifiedAt)
            .HasColumnName("verified_at");

        builder.Property(e => e.IpAddress)
            .HasMaxLength(45)
            .HasColumnName("ip_address");

        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");

        builder.HasOne(d => d.User)
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_email_verification_requests_user");
    }
}
