using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

[Table("purchase_order_lines")]
public class PurchaseOrderLine : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public string Id { get; set; } = null!;
    public string PurchaseOrderId { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;
    public decimal Quantity { get; set; }
    public string? UomId { get; set; }
    public decimal? UnitCost { get; set; }
    public decimal? DiscountPercent { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? LineCost { get; set; }
    public string? Notes { get; set; }
    [Column("must_produce")]
    public decimal? MustProduce { get; set; }

    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }  
    public string? UpdatedBy { get; set; }

    public virtual ICollection<GoodsReceiptLine> GoodsReceiptLines { get; set; } = new List<GoodsReceiptLine>();

    public virtual PurchaseOrder PurchaseOrder { get; set; } = null!;
    public virtual ProductSku ProductSku { get; set; } = null!;
    public virtual UOM? Uom { get; set; }

    public void Configure(EntityTypeBuilder<PurchaseOrderLine> builder)
    {
        builder.HasKey(e => e.Id).HasName("purchase_order_lines_pk");

        builder.ToTable("purchase_order_lines", tb => tb.HasComment("รายการสินค้าในใบสั่งซื้อ"));

        builder.HasIndex(e => e.PurchaseOrderId, "idx_purchase_order_lines_order");
        builder.HasIndex(e => e.ProductSkuId, "idx_purchase_order_lines_product");
        builder.HasIndex(e => e.UomId, "idx_purchase_order_lines_uom");
        builder.HasIndex(e => new { e.PurchaseOrderId, e.ProductSkuId }, "purchase_order_lines_uq")
               .IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);

        builder.Property(e => e.PurchaseOrderId)
            .HasMaxLength(64)
            .HasColumnName("purchase_order_id");

        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");

        builder.Property(e => e.Quantity)
            .HasPrecision(18, 3)
            .HasColumnName("quantity");

        builder.Property(e => e.MustProduce)
            .HasPrecision(18, 3)
            .HasColumnName("must_produce");

        builder.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");

        builder.Property(e => e.UnitCost)
            .HasPrecision(18, 4)
            .HasColumnName("unit_cost");

        builder.Property(e => e.DiscountPercent)
            .HasPrecision(5, 2)
            .HasDefaultValueSql("0")
            .HasColumnName("discount_percent");

        builder.Property(e => e.DiscountAmount)
            .HasPrecision(18, 2)
            .HasDefaultValueSql("0")
            .HasColumnName("discount_amount");

        builder.Property(e => e.LineCost)
            .HasPrecision(18, 2)
            .HasColumnName("line_cost");

        builder.Property(e => e.Notes)
            .HasColumnName("notes");

        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");

        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.HasOne(d => d.PurchaseOrder)
            .WithMany(p => p.PurchaseOrderLines)
            .HasForeignKey(d => d.PurchaseOrderId)
            .HasConstraintName("fk_purchase_order_lines_order");

        builder.HasOne(d => d.ProductSku)
            .WithMany()
            .HasForeignKey(d => d.ProductSkuId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_purchase_order_lines_product_sku");

        builder.HasOne(d => d.Uom)
            .WithMany(u => u.PurchaseOrderLines)
            .HasForeignKey(d => d.UomId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_purchase_order_lines_uom");
    }
}

