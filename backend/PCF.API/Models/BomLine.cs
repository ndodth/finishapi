using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// รายการวัตถุดิบในสูตรการผลิต
/// </summary>
public class BomLine: IEntityTypeConfiguration<BomLine>
{
    [MaxLength(64)]
    public string Id { get; set; } = null!;

    [MaxLength(64)]
    public string BomId { get; set; } = null!;
    public virtual Bom Bom { get; set; } = null!;

    [MaxLength(64)]
    [ForeignKey("ProductSku")]
    public string MaterialId { get; set; } = null!;
    public virtual ProductSku ProductSku { get; set; } = null!;

    public decimal Quantity { get; set; }
    
    [Column("min_quantity")]
    public decimal? MinQuantity { get; set; }

    [MaxLength(64)]
    public string UomId { get; set; } = null!;
    public UOM Uom { get; set; } = null!;

    public int Seq { get; set; }

    /// <summary>
    /// อัตราเสียหาย/สูญเสีย (%)
    /// </summary>
    public decimal? ScrapFactor { get; set; }

    /// <summary>
    /// FIXED, VARIABLE
    /// </summary>
    public string ConsumptionType { get; set; } = null!;
    [MaxLength(255)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
    [MaxLength(64)]
    public string? CreatedBy { get; set; }

    public void Configure(EntityTypeBuilder<BomLine> entity)
    {
            entity.HasKey(e => e.Id).HasName("bom_lines_pk");

            entity.ToTable("bom_lines", tb => tb.HasComment("รายการวัตถุดิบในสูตรการผลิต"));

            entity.HasIndex(e => e.BomId, "idx_bom_lines_bom");

            entity.HasIndex(e => e.MaterialId, "idx_bom_lines_material");

            entity.Property(e => e.Id)
                .HasMaxLength(64)
                .HasColumnName("id")
                .ValueGeneratedOnAdd()
                .HasDefaultValueSql(" ");
            entity.Property(e => e.BomId)
                .HasMaxLength(64)
                .HasColumnName("bom_id");
            entity.Property(e => e.ConsumptionType)
                .HasMaxLength(64)
                .HasDefaultValueSql("'FIXED'::character varying")
                .HasComment("FIXED, VARIABLE")
                .HasColumnName("consumption_type");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy)
                .HasMaxLength(64)
                .HasColumnName("created_by");
            entity.Property(e => e.MaterialId)
                .HasMaxLength(64)
                .HasColumnName("material_id");
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.Quantity)
                .HasPrecision(18, 3)
                .HasColumnName("quantity");
            entity.Property(e => e.ScrapFactor)
                .HasPrecision(5, 2)
                .HasDefaultValueSql("0")
                .HasComment("อัตราเสียหาย/สูญเสีย (%)")
                .HasColumnName("scrap_factor");
            entity.Property(e => e.Seq)
                .HasDefaultValue(0)
                .HasColumnName("seq");
            entity.Property(e => e.UomId)
                .HasMaxLength(64)
                .HasColumnName("uom_id");

            entity.HasOne(d => d.Bom).WithMany(p => p.BomLines)
                .HasForeignKey(d => d.BomId)
                .HasConstraintName("fk_bom_lines_bom");
        }
}
