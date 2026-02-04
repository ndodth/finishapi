using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// สินค้าของผู้จำหน่ายพร้อมราคาและ lead time
/// </summary>
public class SupplierProduct : IEntityTypeConfiguration<SupplierProduct>
{
    public string Id { get; set; } = null!;

    public string SupplierId { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;

    public string? SupplierProductCode { get; set; }

    public MultiLangString? SupplierProductName { get; set; }

    [MaxLength(64)]
    [Column("uom_id")]
    public string UomId { get; set; } = null!;
    public virtual UOM Uom { get; set; } = null!;

    public decimal? UnitPrice { get; set; }

    public string? Currency { get; set; }

    public decimal? MinOrderQty { get; set; }

    public int? LeadTimeDays { get; set; }

    /// <summary>
    /// ผู้จำหน่ายที่แนะนำสำหรับสินค้านี้
    /// </summary>
    public bool? IsPreferred { get; set; }

    public bool? Active { get; set; }

    public DateTime EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
    
    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    public virtual Supplier Supplier { get; set; } = null!;
    public virtual ProductSku ProductSku { get; set; } = null!;

    public void Configure(EntityTypeBuilder<SupplierProduct> builder)
    {
        builder.HasKey(e => e.Id).HasName("supplier_products_pk");

        builder.ToTable("supplier_products", tb => tb.HasComment("สินค้าของผู้จำหน่ายพร้อมราคาและ lead time"));

        builder.HasIndex(e => new { e.EffectiveFrom, e.EffectiveTo }, "idx_supplier_products_effective");

        builder.HasIndex(e => new { e.IsPreferred, e.Active }, "idx_supplier_products_preferred");

        builder.HasIndex(e => e.ProductSkuId, "idx_supplier_products_product");

        builder.HasIndex(e => e.SupplierId, "idx_supplier_products_supplier");

        builder.HasIndex(e => new { e.SupplierId, e.ProductSkuId, e.UomId, e.EffectiveFrom }, "supplier_products_uk").IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
        builder.Property(e => e.Active)
            .HasDefaultValue(true)
            .HasColumnName("active");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.Currency)
            .HasMaxLength(8)
            .HasDefaultValueSql("'THB'::character varying")
            .HasColumnName("currency");
        builder.Property(e => e.EffectiveFrom)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("effective_from");
        builder.Property(e => e.EffectiveTo).HasColumnName("effective_to");
        builder.Property(e => e.IsPreferred)
            .HasDefaultValue(false)
            .HasComment("ผู้จำหน่ายที่แนะนำสำหรับสินค้านี้")
            .HasColumnName("is_preferred");
        builder.Property(e => e.LeadTimeDays).HasColumnName("lead_time_days");
        builder.Property(e => e.MinOrderQty)
            .HasPrecision(18, 3)
            .HasColumnName("min_order_qty");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");
        builder.Property(e => e.SupplierId)
            .HasMaxLength(64)
            .HasColumnName("supplier_id");
        builder.Property(e => e.SupplierProductCode)
            .HasMaxLength(64)
            .HasColumnName("supplier_product_code");
        builder.Property(e => e.SupplierProductName)
            .HasColumnName("supplier_product_name")
            .HasColumnType("jsonb");
        builder.Property(e => e.UnitPrice)
            .HasPrecision(18, 4)
            .HasColumnName("unit_price");
        builder.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.HasOne(d => d.Supplier).WithMany(p => p.SupplierProducts)
            .HasForeignKey(d => d.SupplierId)
            .HasConstraintName("supplier_products_supplier_fk");

        builder.HasOne(d => d.ProductSku).WithMany(v => v.SupplierProducts)
            .HasForeignKey(d => d.ProductSkuId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_supplier_products_product_sku");

        builder.HasOne(d => d.Uom).WithMany(v => v.SupplierProducts)
            .HasForeignKey(d => d.UomId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_supplier_products_uom");
    }
}