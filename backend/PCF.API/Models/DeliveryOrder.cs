using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// คำสั่งส่งสินค้าให้ลูกค้า
/// </summary>
public class DeliveryOrder : IEntityTypeConfiguration<DeliveryOrder>
{
    public string Id { get; set; } = null!;

    public DateTime DeliveryDate { get; set; }

    public DateTime? PlannedTime { get; set; }

    public DateTime? ActualTime { get; set; }

    public string CustomerBranchId { get; set; } = null!;

    public string? DeliveryAddress { get; set; }

    public string? DriverId { get; set; }

    public string? VehicleNo { get; set; }

    /// <summary>
    /// PENDING, PREPARING, IN_TRANSIT, DELIVERED, FAILED, CANCELLED
    /// </summary>
    public string Status { get; set; } = null!;

    /// <summary>
    /// Sales Order ID ที่เชื่อมโยง (optional)
    /// </summary>
    public string? SalesOrderId { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ICollection<DeliveryOrderLine> DeliveryOrderLines { get; set; } = new List<DeliveryOrderLine>();

    public void Configure(EntityTypeBuilder<DeliveryOrder> builder)
    {
        builder.HasKey(e => e.Id).HasName("delivery_orders_pk");

        builder.ToTable("delivery_orders", tb => tb.HasComment("คำสั่งส่งสินค้าให้ลูกค้า"));

        builder.HasIndex(e => e.CustomerBranchId, "idx_delivery_orders_customer");

        builder.HasIndex(e => e.DeliveryDate, "idx_delivery_orders_date");

        builder.HasIndex(e => e.Status, "idx_delivery_orders_status");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        builder.Property(e => e.ActualTime).HasColumnName("actual_time");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.CustomerBranchId)
            .HasMaxLength(64)
            .HasColumnName("customer_branch_id");
        builder.Property(e => e.DeliveryAddress).HasColumnName("delivery_address");
        builder.Property(e => e.DeliveryDate).HasColumnName("delivery_date");
        builder.Property(e => e.DriverId)
            .HasMaxLength(64)
            .HasColumnName("driver_id");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.PlannedTime).HasColumnName("planned_time");
        builder.Property(e => e.Status)
            .HasMaxLength(64)
            .HasDefaultValueSql("'PENDING'::character varying")
            .HasComment("PENDING, PREPARING, IN_TRANSIT, DELIVERED, FAILED, CANCELLED")
            .HasColumnName("status");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");
        builder.Property(e => e.VehicleNo)
            .HasMaxLength(64)
            .HasColumnName("vehicle_no");
        builder.Property(e => e.SalesOrderId)
            .HasMaxLength(64)
            .HasColumnName("sales_order_id");
    }
}
