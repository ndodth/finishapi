using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ใบสั่งขาย - รับคำสั่งซื้อจากลูกค้า
/// </summary>
public class SalesOrder : IEntityTypeConfiguration<SalesOrder>
{
    public string Id { get; set; } = null!;

    public string CustomerId { get; set; } = null!;

    public DateTime OrderDate { get; set; }

    public DateTime? DeliveryDate { get; set; }

    /// <summary>
    /// DRAFT, CONFIRMED, IN_PROGRESS, COMPLETED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;

    public string? WarehouseId { get; set; }

    public string? PaymentTerms { get; set; }

    public string? Notes { get; set; }

    public decimal? TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual Customer Customer { get; set; } = null!;

    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();

    public virtual Warehouse? Warehouse { get; set; }

    public virtual ICollection<SalesOrderUpload> SalesOrderUploads { get; set; } = [];

    public void Configure(EntityTypeBuilder<SalesOrder> builder)
    {
        builder.HasKey(e => e.Id).HasName("sales_orders_pk");
        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        builder.ToTable("sales_orders", tb => tb.HasComment("ใบสั่งขาย - รับคำสั่งซื้อจากลูกค้า"));

        builder.HasIndex(e => e.CustomerId, "idx_sales_orders_customer");

        builder.HasIndex(e => e.OrderDate, "idx_sales_orders_date");

        builder.HasIndex(e => e.DeliveryDate, "idx_sales_orders_delivery_date");

        builder.HasIndex(e => e.Status, "idx_sales_orders_status");

        builder.HasIndex(e => e.WarehouseId, "idx_sales_orders_warehouse");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.CustomerId)
            .HasMaxLength(64)
            .HasColumnName("customer_id");
        builder.Property(e => e.DeliveryDate).HasColumnName("delivery_date");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.OrderDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("order_date");
        builder.Property(e => e.PaymentTerms)
            .HasMaxLength(256)
            .HasColumnName("payment_terms");
        builder.Property(e => e.Status)
            .HasMaxLength(32)
            .HasDefaultValueSql("'DRAFT'::character varying")
            .HasComment("DRAFT, CONFIRMED, IN_PROGRESS, COMPLETED, CANCELLED")
            .HasColumnName("status");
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

        builder.HasOne(d => d.Customer).WithMany(p => p.SalesOrders)
            .HasForeignKey(d => d.CustomerId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_sales_orders_customer");

        builder.HasOne(d => d.Warehouse).WithMany(p => p.SalesOrders)
            .HasForeignKey(d => d.WarehouseId)
            .HasConstraintName("fk_sales_orders_warehouse");
    }
}