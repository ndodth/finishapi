using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// สิทธิ์การมองเห็น Production Line ของ User
/// 1 User สามารถมองเห็นได้หลาย Production Line
/// </summary>
public class UserProductionLine : IEntityTypeConfiguration<UserProductionLine>
{
    public string Id { get; set; } = null!;

    public string UserId { get; set; } = null!;

    public string ProductionLineId { get; set; } = null!;

    public bool Active { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual User User { get; set; } = null!;

    public virtual ProductionLine ProductionLine { get; set; } = null!;

    public void Configure(EntityTypeBuilder<UserProductionLine> builder)
    {
        builder.HasKey(e => e.Id).HasName("user_production_lines_pk");

        builder.ToTable("user_production_lines", tb => tb.HasComment("สิทธิ์การมองเห็น Production Line ของ User - 1 User สามารถมองเห็นได้หลาย Production Line"));

        builder.HasIndex(e => e.UserId, "idx_user_production_lines_user");

        builder.HasIndex(e => e.ProductionLineId, "idx_user_production_lines_line");

        builder.HasIndex(e => new { e.UserId, e.ProductionLineId }, "uk_user_production_lines").IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();
        builder.Property(e => e.Active)
            .HasDefaultValue(true)
            .HasColumnName("active");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.UserId)
            .HasMaxLength(64)
            .HasColumnName("user_id");
        builder.Property(e => e.ProductionLineId)
            .HasMaxLength(64)
            .HasColumnName("production_line_id");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.HasOne(d => d.User).WithMany(u => u.UserProductionLines)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_production_lines_user");

        builder.HasOne(d => d.ProductionLine).WithMany(u => u.UserProductionLines)
            .HasForeignKey(d => d.ProductionLineId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_production_lines_line");
    }
}
