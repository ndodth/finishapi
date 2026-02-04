using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// เก็บโควต้าการจัดสรรสินค้าให้ลูกค้าในแต่ละรอบจัดส่ง
/// </summary>
public class Allocation : IEntityTypeConfiguration<Allocation>
{
    public string Id { get; set; } = null!;

    public string RoundId { get; set; } = null!;

    public string CustomerId { get; set; } = null!;

    public string ProductId { get; set; } = null!;

    public decimal QtyBase { get; set; }
        = 0;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual DeliveryRound Round { get; set; } = null!;

    public virtual Customer Customer { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;

    public void Configure(EntityTypeBuilder<Allocation> builder)
    {
        builder.HasKey(e => e.Id).HasName("allocation_pk");

        builder.ToTable("allocation");

        builder.HasIndex(e => new { e.RoundId, e.CustomerId, e.ProductId }, "allocation_uq")
            .IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");

        builder.Property(e => e.RoundId)
            .HasMaxLength(64)
            .HasColumnName("round_id");

        builder.Property(e => e.CustomerId)
            .HasMaxLength(64)
            .HasColumnName("customer_id");

        builder.Property(e => e.ProductId)
            .HasMaxLength(64)
            .HasColumnName("product_id");

        builder.Property(e => e.QtyBase)
            .HasPrecision(18, 3)
            .HasColumnName("qty_base");

        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");

        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");

        builder.HasOne(d => d.Round)
            .WithMany(p => p.Allocations)
            .HasForeignKey(d => d.RoundId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("allocation_round_id_fk");

        builder.HasOne(d => d.Customer)
            .WithMany()
            .HasForeignKey(d => d.CustomerId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("allocation_customer_fk");

        builder.HasOne(d => d.Product)
            .WithMany()
            .HasForeignKey(d => d.ProductId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("allocation_product_fk");
    }
}
