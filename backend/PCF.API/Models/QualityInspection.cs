using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// บันทึกการตรวจสอบคุณภาพสินค้า (QC)
/// </summary>
public class QualityInspection : IEntityTypeConfiguration<QualityInspection>
{
    public string Id { get; set; } = null!;

    public string ProductionBatchId { get; set; } = null!;

    public DateTime InspectionDate { get; set; }

    public decimal InspectedQuantity { get; set; }

    public decimal PassedQuantity { get; set; }

    public decimal FailedQuantity { get; set; }

    public string? InspectorId { get; set; }

    public string? RejectReason { get; set; }

    /// <summary>
    /// PENDING, APPROVED, REJECTED
    /// </summary>
    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ProductionBatch ProductionBatch { get; set; } = null!;

    public virtual ICollection<RejectStock> RejectStocks { get; set; } = new List<RejectStock>();

    public void Configure(EntityTypeBuilder<QualityInspection> builder)
    {
        builder.HasKey(e => e.Id).HasName("quality_inspections_pk");

        builder.ToTable("quality_inspections", tb => tb.HasComment("บันทึกการตรวจสอบคุณภาพสินค้า (QC)"));

        builder.HasIndex(e => e.ProductionBatchId, "idx_quality_inspections_batch");

        builder.HasIndex(e => e.InspectionDate, "idx_quality_inspections_date");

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
        builder.Property(e => e.FailedQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("failed_quantity");
        builder.Property(e => e.InspectedQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("inspected_quantity");
        builder.Property(e => e.InspectionDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("inspection_date");
        builder.Property(e => e.InspectorId)
            .HasMaxLength(64)
            .HasColumnName("inspector_id");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.PassedQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("passed_quantity");
        builder.Property(e => e.ProductionBatchId)
            .HasMaxLength(64)
            .HasColumnName("production_batch_id");
        builder.Property(e => e.RejectReason).HasColumnName("reject_reason");
        builder.Property(e => e.Status)
            .HasMaxLength(64)
            .HasDefaultValueSql("'PENDING'::character varying")
            .HasComment("PENDING, APPROVED, REJECTED")
            .HasColumnName("status");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.HasOne(d => d.ProductionBatch).WithMany(p => p.QualityInspections)
            .HasForeignKey(d => d.ProductionBatchId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_quality_inspections_batch");
    }
}
