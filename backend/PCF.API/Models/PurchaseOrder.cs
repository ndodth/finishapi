using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ใบสั่งซื้อ - สั่งซื้อวัตถุดิบและสินค้า
/// </summary>
public class PurchaseOrder : IEntityTypeConfiguration<PurchaseOrder>
{
    public string Id { get; set; } = null!;

    public string SupplierId { get; set; } = null!;

    public string? WarehouseId { get; set; }

    public DateTime OrderDate { get; set; }

    public DateTime? ExpectedDeliveryDate { get; set; }

    /// <summary>
    /// RAW_MATERIAL, PACKAGING, OTHERS
    /// </summary>
    public string OrderType { get; set; } = null!;

    /// <summary>
    /// DRAFT, SUBMITTED, APPROVED, CONFIRMED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;

    public string? PaymentTerms { get; set; }

    public string? Notes { get; set; }

    public decimal? TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ICollection<GoodsReceipt> GoodsReceipts { get; set; } = new List<GoodsReceipt>();

    public virtual ICollection<PurchaseOrderLine> PurchaseOrderLines { get; set; } = new List<PurchaseOrderLine>();

    public virtual Supplier Supplier { get; set; } = null!;

    public virtual Warehouse? Warehouse { get; set; }

    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.HasKey(e => e.Id).HasName("purchase_orders_pk");

        builder.ToTable("purchase_orders", tb => tb.HasComment("ใบสั่งซื้อ - สั่งซื้อวัตถุดิบและสินค้า"));

        builder.HasIndex(e => e.OrderDate, "idx_purchase_orders_date");

        builder.HasIndex(e => e.ExpectedDeliveryDate, "idx_purchase_orders_expected_date");

        builder.HasIndex(e => e.Status, "idx_purchase_orders_status");

        builder.HasIndex(e => e.SupplierId, "idx_purchase_orders_supplier");

        builder.HasIndex(e => e.OrderType, "idx_purchase_orders_type");

        builder.HasIndex(e => e.WarehouseId, "idx_purchase_orders_warehouse");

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
        builder.Property(e => e.ExpectedDeliveryDate).HasColumnName("expected_delivery_date");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.OrderDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("order_date");
        builder.Property(e => e.OrderType)
            .HasMaxLength(64)
            .HasDefaultValueSql("'RAW_MATERIAL'::character varying")
            .HasComment("RAW_MATERIAL, PACKAGING, OTHERS")
            .HasColumnName("order_type");
        builder.Property(e => e.PaymentTerms)
            .HasMaxLength(256)
            .HasColumnName("payment_terms");
        builder.Property(e => e.Status)
            .HasMaxLength(32)
            .HasDefaultValueSql("'DRAFT'::character varying")
            .HasComment("DRAFT, SUBMITTED, APPROVED, CONFIRMED, CANCELLED")
            .HasColumnName("status");
        builder.Property(e => e.SupplierId)
            .HasMaxLength(64)
            .HasColumnName("supplier_id");
        builder.Property(e => e.TotalAmount)
            .HasPrecision(18, 2)
            .HasColumnName("total_amount");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");
        builder.Property(e => e.WarehouseId)
            .HasMaxLength(64)
            .HasColumnName("warehouse_id");

        builder.HasOne(d => d.Supplier).WithMany(p => p.PurchaseOrders)
            .HasForeignKey(d => d.SupplierId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_purchase_orders_supplier");

        builder.HasOne(d => d.Warehouse).WithMany(p => p.PurchaseOrders)
            .HasForeignKey(d => d.WarehouseId)
            .HasConstraintName("fk_purchase_orders_warehouse");
    }
}