using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// การเคลื่อนไหวสต็อก - รับ/จ่าย/โอนย้าย
/// </summary>
[Table("stock_moves")]
public class StockMove : IEntityTypeConfiguration<StockMove>
{
    public string Id { get; set; } = null!;

    public string MoveTypeId { get; set; } = null!;

    public string ProductSkuId { get; set; } = null!;

    public string? StockLotId { get; set; }

    public string? FromWarehouseId { get; set; }

    public string? ToWarehouseId { get; set; }

    public decimal Quantity { get; set; }

    public decimal? UnitCost { get; set; }

    public string UomId { get; set; } = null!;

    public DateTime MoveDate { get; set; }

    /// <summary>
    /// เอกสารอ้างอิง: GOODS_RECEIPT, PRODUCTION, DELIVERY, etc.
    /// </summary>
    public string? ReferenceType { get; set; }

    public string? ReferenceId { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual StockMoveType MoveType { get; set; } = null!;

    public virtual StockLot? StockLot { get; set; }

    public void Configure(EntityTypeBuilder<StockMove> builder)
    {
        builder.HasKey(e => e.Id).HasName("stock_moves_pk");

        builder.ToTable("stock_moves", tb => tb.HasComment("การเคลื่อนไหวสต็อก - รับ/จ่าย/โอนย้าย"));

        builder.HasIndex(e => e.MoveDate, "idx_stock_moves_date");

        builder.HasIndex(e => e.FromWarehouseId, "idx_stock_moves_from_warehouse");

        builder.HasIndex(e => e.StockLotId, "idx_stock_moves_lot");

        builder.HasIndex(e => e.ProductSkuId, "idx_stock_moves_product");

        builder.HasIndex(e => new { e.ReferenceType, e.ReferenceId }, "idx_stock_moves_reference");

        builder.HasIndex(e => e.ToWarehouseId, "idx_stock_moves_to_warehouse");

        builder.HasIndex(e => e.MoveTypeId, "idx_stock_moves_type");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.FromWarehouseId)
            .HasMaxLength(64)
            .HasColumnName("from_warehouse_id");
        builder.Property(e => e.MoveDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("move_date");
        builder.Property(e => e.MoveTypeId)
            .HasMaxLength(64)
            .HasColumnName("move_type_id");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");
        builder.Property(e => e.Quantity)
            .HasPrecision(18, 3)
            .HasColumnName("quantity");
        builder.Property(e => e.ReferenceId)
            .HasMaxLength(64)
            .HasColumnName("reference_id");
        builder.Property(e => e.ReferenceType)
            .HasMaxLength(64)
            .HasComment("เอกสารอ้างอิง: GOODS_RECEIPT, PRODUCTION, DELIVERY, etc.")
            .HasColumnName("reference_type");
        builder.Property(e => e.StockLotId)
            .HasMaxLength(64)
            .HasColumnName("stock_lot_id");
        builder.Property(e => e.ToWarehouseId)
            .HasMaxLength(64)
            .HasColumnName("to_warehouse_id");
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

        builder.HasOne(d => d.MoveType).WithMany(p => p.StockMoves)
            .HasForeignKey(d => d.MoveTypeId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_stock_moves_type");

        builder.HasOne(d => d.StockLot).WithMany(p => p.StockMoves)
            .HasForeignKey(d => d.StockLotId)
            .HasConstraintName("fk_stock_moves_lot");
    }
}
