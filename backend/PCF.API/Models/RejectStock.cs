using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// สต็อกสินค้าที่ไม่ผ่าน QC (ตะกร้าขาว/White Basket)
/// </summary>
public class RejectStock : IEntityTypeConfiguration<RejectStock>
{
    public string Id { get; set; } = null!;

    [MaxLength(64)]
    [Column("product_sku_id")]
    public string ProductSkuId { get; set; } = null!;

    public virtual ProductSku ProductSku { get; set; } = null!;
    
    public string ProductId { get; set; } = null!;

    public string? ProductionBatchId { get; set; }

    public string? QualityInspectionId { get; set; }

    public decimal Quantity { get; set; }

    public string? RejectReason { get; set; }

    public DateTime StoredDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    /// <summary>
    /// AVAILABLE, UNAVAILABLE
    /// </summary>
    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ProductionBatch? ProductionBatch { get; set; }

    public virtual QualityInspection? QualityInspection { get; set; }

    public virtual ICollection<StockLot> StockLots { get; set; } = new List<StockLot>();

    public void Configure(EntityTypeBuilder<RejectStock> builder)
    {
        builder.HasKey(e => e.Id).HasName("reject_stocks_pk");

        builder.ToTable("reject_stocks", tb => tb.HasComment("สต็อกสินค้าที่ไม่ผ่าน QC (ตะกร้าขาว/White Basket)"));

        builder.HasIndex(e => e.ProductionBatchId, "idx_reject_stocks_batch");

        builder.HasIndex(e => e.ProductId, "idx_reject_stocks_product");

        builder.HasIndex(e => e.ProductSkuId, "idx_reject_stocks_sku");

        builder.HasIndex(e => e.Status, "idx_reject_stocks_status");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.ExpiryDate).HasColumnName("expiry_date");
        builder.Property(e => e.Notes).HasColumnName("notes");
        
        builder.Property(e => e.ProductId)
            .HasMaxLength(64)
            .HasColumnName("product_id");

        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");

        builder.Property(e => e.ProductionBatchId)
            .HasMaxLength(64)
            .HasColumnName("production_batch_id");
        builder.Property(e => e.QualityInspectionId)
            .HasMaxLength(64)
            .HasColumnName("quality_inspection_id");
        builder.Property(e => e.Quantity)
            .HasPrecision(18, 3)
            .HasColumnName("quantity");
        builder.Property(e => e.RejectReason)
            .HasMaxLength(256)
            .HasColumnName("reject_reason");
        builder.Property(e => e.Status)
            .HasMaxLength(64)
            .HasDefaultValueSql("'UNAVAILABLE'::character varying")
            .HasComment("AVAILABLE, UNAVAILABLE")
            .HasColumnName("status");
        builder.Property(e => e.StoredDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("stored_date");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.HasOne(d => d.ProductionBatch).WithMany(p => p.RejectStocks)
            .HasForeignKey(d => d.ProductionBatchId)
            .HasConstraintName("fk_reject_stocks_batch");

        builder.HasOne(d => d.QualityInspection).WithMany(p => p.RejectStocks)
            .HasForeignKey(d => d.QualityInspectionId)
            .HasConstraintName("fk_reject_stocks_inspection");
            
        builder.HasOne(d => d.ProductSku).WithMany()
            .HasForeignKey(d => d.ProductSkuId)
            .HasConstraintName("fk_reject_stocks_sku");
    }
}
