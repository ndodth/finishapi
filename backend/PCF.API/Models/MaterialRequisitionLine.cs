using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// รายการสินค้าที่เบิกในแต่ละใบเบิก
/// </summary>
[Table("material_requisition_lines")]
public class MaterialRequisitionLine: IEntityTypeConfiguration<MaterialRequisitionLine>
{
    public string Id { get; set; } = null!;

    public string RequisitionId { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;

    public string UomId { get; set; } = null!;

    public decimal Quantity { get; set; }

    public string? RequisitionBy { get; set; }

    public string? StockLotId { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public virtual MaterialRequisition Requisition { get; set; } = null!;

    public virtual StockLot? StockLot { get; set; }

    public void Configure(EntityTypeBuilder<MaterialRequisitionLine> entity)
    {
            entity.HasKey(e => e.Id).HasName("material_requisition_lines_pk");

            entity.ToTable("material_requisition_lines", tb => tb.HasComment("รายการสินค้าที่เบิกในแต่ละใบเบิก"));

            entity.HasIndex(e => e.StockLotId, "idx_material_requisition_lines_lot");

            entity.HasIndex(e => e.ProductSkuId, "idx_material_requisition_lines_product");

            entity.HasIndex(e => e.RequisitionId, "idx_material_requisition_lines_requisition");

            entity.Property(e => e.Id)
                .HasMaxLength(64)
                .HasColumnName("id")
                .ValueGeneratedOnAdd()
                .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy)
                .HasMaxLength(64)
                .HasColumnName("created_by");
            entity.Property(e => e.ProductSkuId)
                .HasMaxLength(64)
                .HasColumnName("product_sku_id");
            entity.Property(e => e.Quantity)
                .HasPrecision(18, 3)
                .HasColumnName("quantity");
            entity.Property(e => e.RequisitionBy)
                .HasMaxLength(64)
                .HasColumnName("requisition_by");
            entity.Property(e => e.RequisitionId)
                .HasMaxLength(64)
                .HasColumnName("requisition_id");
            entity.Property(e => e.StockLotId)
                .HasMaxLength(64)
                .HasColumnName("stock_lot_id");
             entity.Property(e => e.UomId)
                .HasMaxLength(64)
                .HasColumnName("uom_id"); 

            entity.HasOne(d => d.Requisition).WithMany(p => p.MaterialRequisitionLines)
                .HasForeignKey(d => d.RequisitionId)
                .HasConstraintName("fk_material_requisition_lines_req");

            entity.HasOne(d => d.StockLot).WithMany(p => p.MaterialRequisitionLines)
                .HasForeignKey(d => d.StockLotId)
                .HasConstraintName("fk_material_requisition_lines_stock_lot");
        }
}
