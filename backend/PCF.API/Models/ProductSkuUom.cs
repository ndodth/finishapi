using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// การแปลงหน่วยของสินค้า - เช่น 1 กล่อง = 12 ชิ้น
/// </summary>
public class ProductSkuUom: IEntityTypeConfiguration<ProductSkuUom>
{
    public string Id { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;
    public virtual ProductSku ProductSku { get; set; } = null!;

    public string UomId { get; set; } = null!;
    public virtual UOM Uom { get; set; } = null!;

    /// <summary>
    /// อัตราการแปลง เทียบกับ base UOM
    /// </summary>
    public decimal RatioToBase { get; set; }

    public DateTime EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }

    public bool? IsBaseUom { get; set; }

    public bool IsDefaultSell { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public void Configure(EntityTypeBuilder<ProductSkuUom> entity)
    {
            entity.HasKey(e => e.Id).HasName("product_sku_uoms_pk");

            entity.ToTable("product_sku_uoms", tb => tb.HasComment("การแปลงหน่วยของสินค้า - เช่น 1 กล่อง = 12 ชิ้น"));

            entity.HasIndex(e => e.ProductSkuId, "idx_product_sku_uoms_product");

            entity.HasIndex(e => e.UomId, "idx_product_sku_uoms_uom");

            entity.HasIndex(e => new { e.ProductSkuId, e.UomId }, "uk_product_sku_uoms_product_sku_uom").IsUnique();

            entity.Property(e => e.Id)
                .HasMaxLength(64)
                .HasColumnName("id")
                .ValueGeneratedOnAdd()
                .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy)
                .HasMaxLength(64)
                .HasColumnName("created_by");
            entity.Property(e => e.EffectiveFrom).HasColumnName("effective_from");
            entity.Property(e => e.EffectiveTo).HasColumnName("effective_to");
            entity.Property(e => e.IsBaseUom)
                .HasDefaultValue(false)
                .HasColumnName("is_base_uom");
            entity.Property(e => e.IsDefaultSell)
                .HasDefaultValue(false)
                .HasColumnName("is_default_sell");
            entity.Property(e => e.Note).HasColumnName("note");
            entity.Property(e => e.ProductSkuId)
                .HasMaxLength(64)
                .HasColumnName("product_sku_id");
            entity.Property(e => e.RatioToBase)
                .HasPrecision(18, 6)
                .HasDefaultValueSql("1")
                .HasComment("อัตราการแปลง เทียบกับ base UOM")
                .HasColumnName("ratio_to_base");
             entity.Property(e => e.UomId)
                .HasMaxLength(64)
                .HasColumnName("uom_id"); 
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy)
                .HasMaxLength(64)
                .HasColumnName("updated_by");
    }
}
