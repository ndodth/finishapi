using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.API.Models;

namespace PCF.API.Data.Configurations;

public class GoodsReceiptLineConfiguration : IEntityTypeConfiguration<GoodsReceiptLine>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptLine> builder)
    {
        builder.HasKey(e => e.Id).HasName("goods_receipt_lines_pk");

        builder.ToTable("goods_receipt_lines", tb => tb.HasComment("รายการสินค้าที่รับในแต่ละใบรับ"));

        builder.HasIndex(e => e.LotNo, "idx_goods_receipt_lines_lot");
        builder.HasIndex(e => e.PoLineId, "idx_goods_receipt_lines_po_line");
        builder.HasIndex(e => e.ProductSkuId, "idx_goods_receipt_lines_product");
        builder.HasIndex(e => e.ReceiptId, "idx_goods_receipt_lines_receipt");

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

        builder.Property(e => e.ExpiryDate)
            .HasColumnName("expiry_date");

        builder.Property(e => e.LotNo)
            .HasMaxLength(64)
            .HasColumnName("lot_no");

        builder.Property(e => e.ManufactureDate)
            .HasColumnName("manufacture_date");

        builder.Property(e => e.Notes)
            .HasColumnName("notes");

        builder.Property(e => e.PoLineId)
            .HasMaxLength(64)
            .HasColumnName("po_line_id");

        builder.Property(e => e.ProductSkuId)
            .HasMaxLength(64)
            .HasColumnName("product_sku_id");

        builder.Property(e => e.QualityStatus)
            .HasMaxLength(64)
            .HasDefaultValueSql("'PENDING'::character varying")
            .HasComment("PENDING, PASSED, FAILED")
            .HasColumnName("quality_status");

        builder.Property(e => e.ReceiptId)
            .HasMaxLength(64)
            .HasColumnName("receipt_id");

        builder.Property(e => e.ReceivedQuantity)
            .HasPrecision(18, 3)
            .HasColumnName("received_quantity");

        builder.Property(e => e.StockLotId)
            .HasMaxLength(64)
            .HasColumnName("stock_lot_id");

        builder.Property(e => e.UomId)
            .HasMaxLength(64)
            .HasColumnName("uom_id");

        /* 
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");

        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");
        */

        builder.HasOne(d => d.PoLine).WithMany(p => p.GoodsReceiptLines)
            .HasForeignKey(d => d.PoLineId)
            .HasConstraintName("fk_goods_receipt_lines_po_line");

        builder.HasOne(d => d.Receipt).WithMany(p => p.GoodsReceiptLines)
            .HasForeignKey(d => d.ReceiptId)
            .HasConstraintName("fk_goods_receipt_lines_receipt");
    }
}
