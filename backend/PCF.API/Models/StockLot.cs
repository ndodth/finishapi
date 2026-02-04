using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// Stock Lot - ติดตามสต็อกแบบ FIFO/FEFO
/// </summary>

[Table("stock_lots")]
public class StockLot : IEntityTypeConfiguration<StockLot>
{
    public string Id { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;

    public string? WarehouseId { get; set; }

    public decimal Quantity { get; set; }

    public string UomId { get; set; } = null!;

    public DateTime ReceivedDate { get; set; }

    public DateTime? ManufactureDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public decimal? UnitCost { get; set; }

    /// <summary>
    /// GOODS_RECEIPT, PRODUCTION, ADJUSTMENT
    /// </summary>
    public string? SourceType { get; set; }

    public string? ProductionBatchId { get; set; }

    /// <summary>
    /// สินค้ามาจากตะกร้าขาวหรือไม่
    /// </summary>
    public bool? IsReject { get; set; }

    public string? RejectStockId { get; set; }

    /// <summary>
    /// AVAILABLE, RESERVED, QUARANTINE, EXPIRED
    /// </summary>
    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ICollection<MaterialRequisitionLine> MaterialRequisitionLines { get; set; } = new List<MaterialRequisitionLine>();

    public virtual ProductionBatch? ProductionBatch { get; set; }

    public virtual RejectStock? RejectStock { get; set; }

    public virtual ICollection<StockMove> StockMoves { get; set; } = new List<StockMove>();

    public void Configure(EntityTypeBuilder<StockLot> builder)
    {
        builder.HasKey(e => e.Id).HasName("stock_lots_pk");

        builder.ToTable("stock_lots", tb => tb.HasComment("Stock Lot - ติดตามสต็อกแบบ FIFO/FEFO"));

        builder.HasIndex(e => e.ExpiryDate, "idx_stock_lots_expiry");

        builder.HasIndex(e => e.ProductSkuId, "idx_stock_lots_product");

        builder.HasIndex(e => e.SourceType, "idx_stock_lots_source");

        builder.HasIndex(e => e.Status, "idx_stock_lots_status");

        builder.HasIndex(e => e.WarehouseId, "idx_stock_lots_warehouse");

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
        builder.Property(e => e.ExpiryDate).HasColumnName("expiry_date");
        builder.Property(e => e.IsReject)
            .HasDefaultValue(false)
            .HasComment("สินค้ามาจากตะกร้าขาวหรือไม่")
            .HasColumnName("is_reject");
        builder.Property(e => e.ManufactureDate).HasColumnName("manufacture_date");
        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");
        builder.Property(e => e.ProductionBatchId)
            .HasMaxLength(64)
            .HasColumnName("production_batch_id");
        builder.Property(e => e.Quantity)
            .HasPrecision(18, 3)
            .HasColumnName("quantity");
        builder.Property(e => e.ReceivedDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("received_date");
        builder.Property(e => e.RejectStockId)
            .HasMaxLength(64)
            .HasColumnName("reject_stock_id");
        builder.Property(e => e.SourceType)
            .HasMaxLength(64)
            .HasComment("GOODS_RECEIPT, PRODUCTION, ADJUSTMENT")
            .HasColumnName("source_type");
        builder.Property(e => e.Status)
            .HasMaxLength(64)
            .HasDefaultValueSql("'AVAILABLE'::character varying")
            .HasComment("AVAILABLE, RESERVED, QUARANTINE, EXPIRED")
            .HasColumnName("status");
        builder.Property(e => e.UnitCost)
            .HasPrecision(18, 4)
            .HasColumnName("unit_cost");
        builder.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");
        builder.Property(e => e.WarehouseId)
            .HasMaxLength(64)
            .HasColumnName("warehouse_id");

        builder.HasOne(d => d.ProductionBatch).WithMany(p => p.StockLots)
            .HasForeignKey(d => d.ProductionBatchId)
            .HasConstraintName("fk_stock_lots_production_batch");

        builder.HasOne(d => d.RejectStock).WithMany(p => p.StockLots)
            .HasForeignKey(d => d.RejectStockId)
            .HasConstraintName("fk_stock_lots_reject_stock");
    }
}
