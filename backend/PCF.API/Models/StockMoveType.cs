using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ประเภทการเคลื่อนไหวสต็อก
/// </summary>
[Table("stock_move_types")]
public class StockMoveType : IEntityTypeConfiguration<StockMoveType>
{
    public string Id { get; set; } = null!;

    public string? Code { get; set; }

    public MultiLangString Name { get; set; } = null!;

    public string? Description { get; set; }

    /// <summary>
    /// IN=รับเข้า, OUT=จ่ายออก, TRANSFER=โอนย้าย, ADJUSTMENT=ปรับปรุง
    /// </summary>
    public string Direction { get; set; } = null!;

    public bool Active { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public virtual ICollection<StockMove> StockMoves { get; set; } = new List<StockMove>();

    public void Configure(EntityTypeBuilder<StockMoveType> builder)
    {
        builder.HasKey(e => e.Id).HasName("stock_move_types_pk");

        builder.ToTable("stock_move_types", tb => tb.HasComment("ประเภทการเคลื่อนไหวสต็อก"));

        builder.HasIndex(e => e.Active, "idx_stock_move_types_active");

        builder.HasIndex(e => e.Code, "idx_stock_move_types_code");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        builder.Property(e => e.Active)
            .HasDefaultValue(true)
            .HasColumnName("active");
        builder.Property(e => e.Code)
            .HasMaxLength(32)
            .HasColumnName("code");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.Description).HasColumnName("description");
        builder.Property(e => e.Direction)
            .HasMaxLength(32)
            .HasComment("IN=รับเข้า, OUT=จ่ายออก, TRANSFER=โอนย้าย, ADJUSTMENT=ปรับปรุง")
            .HasColumnName("direction");
        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");
    }
}
