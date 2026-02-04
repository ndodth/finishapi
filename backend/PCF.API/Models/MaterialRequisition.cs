using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ใบเบิกวัตถุดิบเพื่อการผลิต
/// </summary>
[Table("material_requisitions")]

public class MaterialRequisition : IEntityTypeConfiguration<MaterialRequisition>
{
    public string Id { get; set; } = null!;

    public string ProductionOrderId { get; set; } = null!;

    public DateTime RequisitionDate { get; set; }

    public decimal Quantity { get; set; }

    public string UomId { get; set; } = null!;

    public string? RequestedBy { get; set; }

    public string? WarehouseId { get; set; }

    /// <summary>
    /// PENDING, APPROVED, ISSUED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ICollection<MaterialRequisitionLine> MaterialRequisitionLines { get; set; } = new List<MaterialRequisitionLine>();

    public virtual ProductionOrder ProductionOrder { get; set; } = null!;

    public void Configure(EntityTypeBuilder<MaterialRequisition> entity)
    {
        entity.HasKey(e => e.Id).HasName("material_requisitions_pk");

        entity.ToTable("material_requisitions", tb => tb.HasComment("ใบเบิกวัตถุดิบเพื่อการผลิต"));

        entity.HasIndex(e => e.ProductionOrderId, "idx_material_requisitions_production_order");

        entity.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        
        entity.Property(e => e.ProductionOrderId)
            .HasMaxLength(64)
            .HasColumnName("production_order_id");
        
        entity.Property(e => e.RequisitionDate)
            .HasColumnName("requisition_date");
        
        entity.Property(e => e.Quantity)
            .HasPrecision(18, 3)
            .HasColumnName("quantity");
        
        entity.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");
        
        entity.Property(e => e.RequestedBy)
            .HasMaxLength(64)
            .HasColumnName("requested_by");
        
        entity.Property(e => e.WarehouseId)
            .HasMaxLength(64)
            .HasColumnName("warehouse_id");
        
        entity.Property(e => e.Status)
            .HasMaxLength(32)
            .HasColumnName("status");
        
        entity.Property(e => e.Notes)
            .HasColumnName("notes");
        
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        
        entity.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        
        entity.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        entity.HasOne(d => d.ProductionOrder)
            .WithMany(p => p.MaterialRequisitions)
            .HasForeignKey(d => d.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_material_requisitions_production_order");
    }
}
