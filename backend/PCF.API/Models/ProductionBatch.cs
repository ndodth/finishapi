using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;
[Table("production_batches")]
/// <summary>
/// รอบการผลิต (Batch) - บันทึกผลการผลิตแต่ละครั้ง
/// </summary>
public class ProductionBatch : IEntityTypeConfiguration<ProductionBatch>
{
    public string Id { get; set; } = null!;

    public string ProductionOrderId { get; set; } = null!;

    public DateTime ProductionDate { get; set; }

    public decimal ProducedQuantity { get; set; }

    /// <summary>
    /// จำนวนสินค้าที่ผ่าน QC
    /// </summary>
    public decimal GoodQuantity { get; set; }

    /// <summary>
    /// จำนวนสินค้าที่ไม่ผ่าน QC (เก็บเข้าตะกร้าขาว)
    /// </summary>
    public decimal RejectQuantity { get; set; }

    /// <summary>
    /// จำนวนสินค้าคัดทิ้ง
    /// </summary>
    public decimal FailQuantity { get; set; }

    public string? ProducedBy { get; set; }

    public string? Supervisor { get; set; }

    /// <summary>
    /// IN_PROGRESS, QC_PENDING, COMPLETED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ICollection<DeliveryOrderLine> DeliveryOrderLines { get; set; } = new List<DeliveryOrderLine>();

    public virtual ProductionOrder ProductionOrder { get; set; } = null!;

    public virtual ICollection<QualityInspection> QualityInspections { get; set; } = new List<QualityInspection>();

    public virtual ICollection<RejectStock> RejectStocks { get; set; } = new List<RejectStock>();

    public virtual ICollection<StockLot> StockLots { get; set; } = new List<StockLot>();

    public void Configure(EntityTypeBuilder<ProductionBatch> builder)
    {
        builder.HasKey(e => e.Id).HasName("production_batches_pk");

        builder.ToTable("production_batches", tb => tb.HasComment("รอบการผลิต (Batch) - บันทึกผลการผลิตแต่ละครั้ง"));

        builder.HasIndex(e => e.ProductionDate, "idx_production_batches_date");

        builder.HasIndex(e => e.ProductionOrderId, "idx_production_batches_order");

        builder.HasIndex(e => e.Status, "idx_production_batches_status");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.FailQuantity)
            .HasPrecision(18, 3)
            .HasComment("จำนวนสินค้าคัดทิ้ง")
            .HasColumnName("fail_quantity");
        builder.Property(e => e.GoodQuantity)
            .HasPrecision(18, 3)
            .HasComment("จำนวนสินค้าที่ผ่าน QC")
            .HasColumnName("good_quantity");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.ProducedBy)
            .HasMaxLength(64)
            .HasColumnName("produced_by");
        builder.Property(e => e.ProducedQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("produced_quantity");
        builder.Property(e => e.ProductionDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("production_date");
        builder.Property(e => e.ProductionOrderId)
            .HasMaxLength(64)
            .HasColumnName("production_order_id");
        builder.Property(e => e.RejectQuantity)
            .HasPrecision(18, 3)
            .HasComment("จำนวนสินค้าที่ไม่ผ่าน QC (เก็บเข้าตะกร้าขาว)")
            .HasColumnName("reject_quantity");
        builder.Property(e => e.Status)
            .HasMaxLength(64)
            .HasDefaultValueSql("'IN_PROGRESS'::character varying")
            .HasComment("IN_PROGRESS, QC_PENDING, COMPLETED, CANCELLED")
            .HasColumnName("status");
        builder.Property(e => e.Supervisor)
            .HasMaxLength(64)
            .HasColumnName("supervisor");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.HasOne(d => d.ProductionOrder).WithMany(p => p.ProductionBatches)
            .HasForeignKey(d => d.ProductionOrderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_production_batches_order");
    }
}
