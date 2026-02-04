using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// สูตรการผลิต (Bill of Materials)
/// </summary>
public class Bom: IEntityTypeConfiguration<Bom>
{
    public string Id { get; set; } = null!;
    
    public string ProductSkuId { get; set; } = null!;
    public virtual ProductSku ProductSku { get; set; } = null!;

    [MaxLength(100)]
    public string Version { get; set; } = null!;

    public decimal Quantity { get; set; }

    public string? UomId { get; set; }
    public virtual UOM? Uom { get; set; }

    /// <summary>
    /// DRAFT, ACTIVE, OBSOLETE
    /// </summary>
    public string Status { get; set; } = null!;

    public DateTime? EffectiveDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    /// <summary>
    /// PRODUCTION, PACKAGING, ASSEMBLY
    /// </summary>
    public string BomType { get; set; } = null!;

    [MaxLength(255)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    [MaxLength(64)]
    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(64)]
    public string? UpdatedBy { get; set; }

    public virtual ICollection<BomLine> BomLines { get; set; } = new List<BomLine>();

    public virtual ICollection<ProductionOrder> ProductionOrders { get; set; } = new List<ProductionOrder>();

    public void Configure(EntityTypeBuilder<Bom> entity)
    {
            entity.HasKey(e => e.Id).HasName("boms_pk");

            entity.ToTable("boms", tb => tb.HasComment("สูตรการผลิต (Bill of Materials)"));

            entity.HasIndex(e => e.EffectiveDate, "idx_boms_effective_date");

            entity.HasIndex(e => e.ProductSkuId, "idx_boms_product_sku");
            
            entity.HasIndex(e => e.Status, "idx_boms_status");

            entity.HasIndex(e => new { e.ProductSkuId, e.Version }, "uk_bom_product_version").IsUnique();

            entity.Property(e => e.Id)
                .HasMaxLength(64)
                .HasColumnName("id")
                .ValueGeneratedOnAdd()
                .HasDefaultValueSql(" ");
            entity.Property(e => e.BomType)
                .HasMaxLength(64)
                .HasDefaultValueSql("'PRODUCTION'::character varying")
                .HasComment("PRODUCTION, PACKAGING, ASSEMBLY")
                .HasColumnName("bom_type");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy)
                .HasMaxLength(64)
                .HasColumnName("created_by");
            entity.Property(e => e.EffectiveDate).HasColumnName("effective_date");
            entity.Property(e => e.ExpiryDate).HasColumnName("expiry_date");
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.ProductSkuId)
                .HasMaxLength(64)
                .HasColumnName("product_sku_id");
            entity.Property(e => e.Quantity)
                .HasPrecision(18, 3)
                .HasDefaultValueSql("1")
                .HasColumnName("quantity");
            entity.Property(e => e.Status)
                .HasMaxLength(64)
                .HasDefaultValueSql("'DRAFT'::character varying")
                .HasComment("DRAFT, ACTIVE, OBSOLETE")
                .HasColumnName("status");
             entity.Property(e => e.UomId)
                .HasMaxLength(64)
                .HasColumnName("uom_id"); 
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy)
                .HasMaxLength(64)
                .HasColumnName("updated_by");
            entity.Property(e => e.Version)
                .HasMaxLength(64)
                .HasDefaultValueSql("'1.0'::character varying")
                .HasColumnName("version");

            entity.HasOne(e => e.ProductSku)
                .WithMany(e => e.Boms)
                .HasForeignKey(e => e.ProductSkuId)
                .OnDelete(DeleteBehavior.Cascade);
        }
}
