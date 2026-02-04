using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// เชื่อมลูกค้ากับ price list ที่ใช้งานอยู่
/// </summary>
public class CustomerPriceList : IEntityTypeConfiguration<CustomerPriceList>
{
    public string Id { get; set; } = null!;

    public string CustomerId { get; set; } = null!;

    public string PriceListId { get; set; } = null!;

    public bool Active { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual Customer Customer { get; set; } = null!;

    public void Configure(EntityTypeBuilder<CustomerPriceList> builder)
    {
        builder.HasKey(e => e.Id).HasName("customer_price_list_pk");

        builder.ToTable("customer_price_list");

        builder.HasIndex(e => new { e.CustomerId, e.PriceListId }, "customer_price_list_uq")
            .IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");

        builder.Property(e => e.CustomerId)
            .HasMaxLength(64)
            .HasColumnName("customer_id");

        builder.Property(e => e.PriceListId)
            .HasMaxLength(64)
            .HasColumnName("price_list_id");

        builder.Property(e => e.Active)
            .HasDefaultValue(true)
            .HasColumnName("active");

        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");

        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");

        builder.HasOne(d => d.Customer)
            .WithMany()
            .HasForeignKey(d => d.CustomerId)
            .HasConstraintName("customer_price_list_customer_fk");
    }
}
