using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.API.Models;

namespace PCF.API.Data.Configurations;

public class GoodsReceiptConfiguration : IEntityTypeConfiguration<GoodsReceipt>
{
    public void Configure(EntityTypeBuilder<GoodsReceipt> builder)
    {
        builder.HasKey(e => e.Id).HasName("goods_receipts_pk");

        builder.ToTable("goods_receipts", tb => tb.HasComment("ใบรับสินค้า/วัตถุดิบ (Goods Receipt)"));

        builder.HasIndex(e => e.ReceiptDate, "idx_goods_receipts_date");
        builder.HasIndex(e => e.PurchaseOrderId, "idx_goods_receipts_po");

        builder.HasIndex(e => e.PurchaseOrderId, "udx_goods_receipts_po")
            .IsUnique()
            .HasFilter("purchase_order_id IS NOT NULL");
            
        builder.HasIndex(e => e.Status, "idx_goods_receipts_status");
        builder.HasIndex(e => e.WarehouseId, "idx_goods_receipts_warehouse");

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

        builder.Property(e => e.DeliveryNoteNo)
            .HasMaxLength(64)
            .HasComment("เอกสารอ้างอิง/ใบส่งสินค้า")
            .HasColumnName("delivery_note_no");

        builder.Property(e => e.InvoiceNo)
            .HasMaxLength(64)
            .HasComment("เอกสารอ้างอิง/ใบกํากับภาษี")
            .HasColumnName("invoice_no");

        builder.Property(e => e.Notes)
            .HasComment("หมายเหตุ")
            .HasColumnName("notes");

        builder.Property(e => e.PurchaseOrderId)
            .HasMaxLength(64)
            .HasComment("ใบสั่งซื้อ - สั่งซื้อวัตถุดิบและสินค้า - เป็น NULL กรณีไม่มีใบสั่งซื้อ")
            .HasColumnName("purchase_order_id");

        builder.Property(e => e.ReceiptDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("receipt_date");

        builder.Property(e => e.ReceivedBy)
            .HasMaxLength(64)
            .HasComment("ผู้รับสินค้า")
            .HasColumnName("received_by");

        builder.Property(e => e.Status)
            .HasMaxLength(64)
            .HasDefaultValueSql("'DRAFT'::character varying")
            .HasComment("CONFIRMED, CANCELLED, REJECTED, COMPLETED, INCOMPLETED")
            .HasColumnName("status");

        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");

        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");

        builder.Property(e => e.WarehouseId)
            .HasMaxLength(64)
            .HasColumnName("warehouse_id");

        builder.HasOne(d => d.PurchaseOrder).WithMany(p => p.GoodsReceipts)
            .HasForeignKey(d => d.PurchaseOrderId)
            .HasConstraintName("fk_goods_receipts_po");

        builder.HasOne(d => d.Warehouse).WithMany(p => p.GoodsReceipts)
            .HasForeignKey(d => d.WarehouseId)
            .HasConstraintName("fk_goods_receipts_warehouse");
    }
}
