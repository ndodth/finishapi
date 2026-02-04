using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// คลังสินค้า - ข้อมูลคลังเก็บสินค้า
/// </summary>
public class Warehouse : IEntityTypeConfiguration<Warehouse>
{
    public string Id { get; set; } = null!;

    public string Code { get; set; } = null!;

    public MultiLangString Name { get; set; } = null!;

    /// <summary>
    /// MAIN, BRANCH, TRANSIT, QUARANTINE
    /// </summary>
    public string? WarehouseType { get; set; }

    public string? ManagerId { get; set; }

    public bool Active { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }


    public string? UpdatedBy { get; set; }

    public string? RegionId { get; set; }


    public virtual ICollection<GoodsReceipt> GoodsReceipts { get; set; } = new List<GoodsReceipt>();

    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();

    public virtual ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();

    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();

    public virtual Region? Region { get; set; }

    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {

        builder.HasKey(e => e.Id).HasName("warehouses_pk");
        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        builder.ToTable("warehouses", tb => tb.HasComment("คลังสินค้า - ข้อมูลคลังเก็บสินค้า"));

        builder.HasIndex(e => e.Active, "idx_warehouses_active");

        builder.HasIndex(e => e.Code, "idx_warehouses_code");

        builder.HasIndex(e => e.WarehouseType, "idx_warehouses_type");

        builder.HasIndex(e => e.Code, "warehouses_code_uq").IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        builder.Property(e => e.Active)
            .HasDefaultValue(true)
            .HasColumnName("active");
        builder.Property(e => e.Code)
            .HasMaxLength(64)
            .HasColumnName("code");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.ManagerId)
            .HasMaxLength(64)
            .HasColumnName("manager_id");
        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");
        builder.Property(e => e.DeletedAt)
            .HasColumnName("deleted_at");
        builder.Property(e => e.WarehouseType)
            .HasMaxLength(32)
            .HasComment("MAIN, BRANCH, TRANSIT, QUARANTINE")
            .HasColumnName("warehouse_type");
        builder.Property(e => e.RegionId)
            .HasMaxLength(64)
            .HasColumnName("region_id");

        builder.HasOne(d => d.Region)
            .WithMany(p => p.Warehouses)
            .HasForeignKey(d => d.RegionId)
            .HasConstraintName("warehouses_regions_fk");
    }
}