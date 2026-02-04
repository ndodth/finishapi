using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// รายการสินค้าในแต่ละคำสั่งส่ง
/// </summary>
public class DeliveryOrderLine : IEntityTypeConfiguration<DeliveryOrderLine>
{
    public string Id { get; set; } = null!;

    public string DeliveryOrderId { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;

    public string? ProductionBatchId { get; set; }

    public decimal OrderedQuantity { get; set; }

    public decimal DeliveredQuantity { get; set; }

    public string UomId { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public virtual DeliveryOrder DeliveryOrder { get; set; } = null!;

    public virtual ProductionBatch? ProductionBatch { get; set; }

    public void Configure(EntityTypeBuilder<DeliveryOrderLine> builder)
    {
        builder.HasKey(e => e.Id).HasName("delivery_order_lines_pk");

        builder.ToTable("delivery_order_lines", tb => tb.HasComment("รายการสินค้าในแต่ละคำสั่งส่ง"));

        builder.HasIndex(e => e.ProductionBatchId, "idx_delivery_order_lines_batch");

        builder.HasIndex(e => e.DeliveryOrderId, "idx_delivery_order_lines_delivery");

        builder.HasIndex(e => e.ProductSkuId, "idx_delivery_order_lines_product");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.DeliveredQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("delivered_quantity");
        builder.Property(e => e.DeliveryOrderId)
            .HasMaxLength(64)
            .HasColumnName("delivery_order_id");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.OrderedQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("ordered_quantity");
        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");
        builder.Property(e => e.ProductionBatchId)
            .HasMaxLength(64)
            .HasColumnName("production_batch_id");
        builder.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");

        builder.HasOne(d => d.DeliveryOrder).WithMany(p => p.DeliveryOrderLines)
            .HasForeignKey(d => d.DeliveryOrderId)
            .HasConstraintName("fk_delivery_order_lines_delivery");

        builder.HasOne(d => d.ProductionBatch).WithMany(p => p.DeliveryOrderLines)
            .HasForeignKey(d => d.ProductionBatchId)
            .HasConstraintName("fk_delivery_order_lines_batch");
    }
}
