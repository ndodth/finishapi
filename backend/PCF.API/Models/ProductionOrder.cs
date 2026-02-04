using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// คำสั่งผลิตสินค้า
/// </summary>
public class ProductionOrder : IEntityTypeConfiguration<ProductionOrder>
{
    public string Id { get; set; } = null!;

    public string OrderId { get; set; } = null!;

    public virtual SalesOrder? SalesOrder { get; set; }

    public string ProductionLineId { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;

    public string? BomId { get; set; }

    public decimal TargetQuantity { get; set; }

    public string UomId { get; set; } = null!;

    public DateTime ProductionDate { get; set; }

    public DateTime? DueDate { get; set; }

    /// <summary>
    /// OPEN, IN_PROGRESS, COMPLETED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual Bom? Bom { get; set; }

    public virtual ICollection<MaterialRequisition> MaterialRequisitions { get; set; } = new List<MaterialRequisition>();

    public virtual ICollection<ProductionBatch> ProductionBatches { get; set; } = new List<ProductionBatch>();

    public virtual ProductionLine ProductionLine { get; set; } = null!;

    public void Configure(EntityTypeBuilder<ProductionOrder> builder)
    {
        builder.HasKey(e => e.Id).HasName("production_orders_pk");

        builder.ToTable("production_orders", tb => tb.HasComment("คำสั่งผลิตสินค้า"));

        builder.HasIndex(e => e.BomId, "idx_production_orders_bom");

        builder.HasIndex(e => e.ProductionDate, "idx_production_orders_date");

        builder.HasIndex(e => e.ProductionLineId, "idx_production_orders_line");

        builder.HasIndex(e => e.ProductSkuId, "idx_production_orders_product");

        builder.HasIndex(e => e.Status, "idx_production_orders_status");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        builder.Property(e => e.BomId)
            .HasMaxLength(64)
            .HasColumnName("bom_id");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.DueDate).HasColumnName("due_date");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.OrderId)
            .HasMaxLength(64)
            .HasColumnName("order_id");
        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");
        builder.Property(e => e.ProductionDate).HasColumnName("production_date");
        builder.Property(e => e.ProductionLineId)
            .HasMaxLength(64)
            .HasColumnName("production_line_id");
        builder.Property(e => e.Status)
            .HasMaxLength(64)
            .HasDefaultValueSql("'OPEN'::character varying")
            .HasComment("OPEN, IN_PROGRESS, COMPLETED, CANCELLED")
            .HasColumnName("status");
        builder.Property(e => e.TargetQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("target_quantity");
        builder.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.HasOne(d => d.Bom).WithMany(p => p.ProductionOrders)
            .HasForeignKey(d => d.BomId)
            .HasConstraintName("fk_production_orders_bom");

        builder.HasOne(d => d.ProductionLine).WithMany(p => p.ProductionOrders)
            .HasForeignKey(d => d.ProductionLineId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_production_orders_line");

        builder.HasOne(d => d.SalesOrder).WithMany()
            .HasForeignKey(d => d.OrderId)
            .IsRequired(false) // Assuming OrderId can be something else or null in some contexts, but schema says NOT NULL. Let's check relation.
            .HasConstraintName("fk_production_orders_order");
    }
}
