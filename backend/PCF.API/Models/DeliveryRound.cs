using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// รอบการจัดส่งประจำวัน
/// </summary>
public class DeliveryRound : IEntityTypeConfiguration<DeliveryRound>
{
    public string Id { get; set; } = null!;

    public DateTime RoundDate { get; set; }

    public int RoundNo { get; set; } = 1;

    public DateTime StartTime { get; set; }

    public string Status { get; set; } = "OPEN";

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<Allocation> Allocations { get; set; } = new List<Allocation>();

    public void Configure(EntityTypeBuilder<DeliveryRound> builder)
    {
        builder.HasKey(e => e.Id).HasName("delivery_round_pk");

        builder.ToTable("delivery_round");

        builder.HasIndex(e => new { e.RoundDate, e.RoundNo }, "round_uq")
            .IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");

        builder.Property(e => e.RoundDate)
            .HasColumnName("round_date");

        builder.Property(e => e.RoundNo)
            .HasDefaultValue(1)
            .HasColumnName("round_no");

        builder.Property(e => e.StartTime)
            .HasColumnName("start_time");

        builder.Property(e => e.Status)
            .HasMaxLength(32)
            .HasDefaultValueSql("'OPEN'::character varying")
            .HasColumnName("status");

        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");

        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
    }
}
