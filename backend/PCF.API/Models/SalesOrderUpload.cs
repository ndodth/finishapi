using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

public class SalesOrderUpload: IEntityTypeConfiguration<SalesOrderUpload>
{
    [MaxLength(64)]
    public string Id { get; set; } = null!;

    [MaxLength(255)]
    public string FileName { get; set; } = null!;

    [MaxLength(255)]
    public string FilePath { get; set; } = null!;

    [MaxLength(255)]
    public string FileType { get; set; } = null!;

    [MaxLength(64)]
    public string SalesOrderId { get; set; } = null!;
    public virtual SalesOrder SalesOrder { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public bool Active { get; set; } = true;

    public void Configure(EntityTypeBuilder<SalesOrderUpload> builder)
    {

            builder.HasKey(e => e.Id).HasName("sales_order_uploads_pk");
        
            builder.ToTable("sales_order_uploads");
        
            builder.Property(e => e.Id)
                .HasMaxLength(64)
                .HasColumnName("id")
                .ValueGeneratedOnAdd()
                .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            builder.Property(e => e.Active)
                .HasDefaultValue(true)
                .HasColumnName("active");
            builder.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            builder.Property(e => e.CreatedBy)
                .HasMaxLength(64)
                .HasColumnName("created_by");
            builder.Property(e => e.FileName).HasColumnName("file_name");
            builder.Property(e => e.FilePath).HasColumnName("file_path");
            builder.Property(e => e.FileType).HasColumnName("file_type");
            builder.Property(e => e.SalesOrderId)
                .HasMaxLength(64)
                .HasColumnName("sales_order_id");
    }
}
