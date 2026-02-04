using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// รายการสินค้าในใบสั่งขาย
/// </summary>
public class SalesOrderLine : IEntityTypeConfiguration<SalesOrderLine>
{
    public string Id { get; set; } = null!;

    public string OrderId { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;

    /// <summary>
    /// สาขาของลูกค้า
    /// </summary>
    public string? CustomerBranchId { get; set; }

    public decimal Quantity { get; set; }

    public string UomId { get; set; } = null!;

    public decimal? UnitPrice { get; set; }

    public decimal? DiscountPercent { get; set; }

    public decimal? DiscountAmount { get; set; }

    public decimal? LineTotal { get; set; }

    public string? Notes { get; set; }

    public string? DocNo { get; set; }

    public string? WarehouseId { get; set; }

    public string? RegionId { get; set; }

    public decimal? CommissionPercent { get; set; }

    public decimal? CommissionAmount { get; set; }
    public decimal? Payback { get; set; }


    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    // public DateTime UpdatedAt { get; set; }

    // public string? UpdatedBy { get; set; }

    public virtual SalesOrder Order { get; set; } = null!;

    public virtual Warehouse? Warehouse { get; set; }

    public virtual Region? Region { get; set; }

    public virtual ProductSku? ProductSku { get; set; }
    public virtual UOM? Uom { get; set; }

    public void Configure(EntityTypeBuilder<SalesOrderLine> builder)
    {
        builder.HasKey(e => e.Id).HasName("sales_order_lines_pk");
        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        builder.ToTable("sales_order_lines", tb => tb.HasComment("รายการสินค้าในใบสั่งขาย"));

        builder.HasIndex(e => e.CustomerBranchId, "idx_sales_order_lines_branch");

        builder.HasIndex(e => e.OrderId, "idx_sales_order_lines_order");

        builder.HasIndex(e => e.ProductSkuId, "idx_sales_order_lines_product");

        builder.HasIndex(e => e.UomId, "idx_sales_order_lines_uom");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.CustomerBranchId)
            .HasMaxLength(64)
            .HasComment("สาขาของลูกค้า")
            .HasColumnName("customer_branch_id");
        builder.Property(e => e.DiscountAmount)
            .HasPrecision(18, 2)
            .HasDefaultValueSql("0")
            .HasColumnName("discount_amount");
        builder.Property(e => e.DiscountPercent)
            .HasPrecision(5, 2)
            .HasDefaultValueSql("0")
            .HasColumnName("discount_percent");
        builder.Property(e => e.LineTotal)
            .HasPrecision(18, 2)
            .HasColumnName("line_total");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.DocNo)
            .HasMaxLength(64)
            .HasColumnName("doc_no");
        builder.Property(e => e.OrderId)
            .HasMaxLength(64)
            .HasColumnName("order_id");
        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");
        builder.Property(e => e.Quantity)
            .HasPrecision(18, 3)
            .HasColumnName("quantity");
        builder.Property(e => e.UnitPrice)
            .HasPrecision(18, 4)
            .HasColumnName("unit_price");
        builder.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");
        builder.Property(e => e.WarehouseId)
            .HasMaxLength(64)
            .HasColumnName("warehouse_id");
        builder.Property(e => e.RegionId)
            .HasMaxLength(64)
            .HasColumnName("region_id");
        builder.Property(e => e.CommissionPercent)
            .HasPrecision(5, 2)
            .HasDefaultValueSql("0")
            .HasColumnName("commission_percent");
        builder.Property(e => e.CommissionAmount)
            .HasPrecision(18, 2)
            .HasDefaultValueSql("0")
            .HasColumnName("commission_amount");

        builder.Property(e => e.Payback)
            .HasPrecision(18, 2)
            .HasDefaultValueSql("0")
            .HasColumnName("payback");



        // builder.Property(e => e.UpdatedAt)
        //     .HasDefaultValueSql("CURRENT_TIMESTAMP")
        //     .HasColumnName("updated_at");

        // builder.Property(e => e.UpdatedBy)
        //     .HasMaxLength(64)
        //     .HasColumnName("updated_by");

        builder.HasOne(d => d.Order).WithMany(p => p.SalesOrderLines)
            .HasForeignKey(d => d.OrderId)
            //.OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_sales_order_lines_order");

        builder.HasOne(d => d.Warehouse)
            .WithMany(p => p.SalesOrderLines)
            .HasForeignKey(d => d.WarehouseId)
            .HasConstraintName("sales_order_lines_warehouses_fk");

        builder.HasOne(d => d.Region)
            .WithMany(p => p.SalesOrderLines)
            .HasForeignKey(d => d.RegionId)
            .HasConstraintName("sales_order_lines_regions_fk");
            
        builder.HasOne(d => d.Uom)
            .WithMany(p => p.SalesOrderLines)
            .HasForeignKey(d => d.UomId)
            .HasConstraintName("sales_order_lines_uoms_fk");
    }
}