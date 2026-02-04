using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ภาค/เขตการขาย - ใช้ผูกกับคลังสินค้าและรายการขายเพื่อออกรายงานตามภูมิภาค
/// </summary>
public class Region : IEntityTypeConfiguration<Region>
{
    public string Id { get; set; } = null!;

    public MultiLangString Name { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();

    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();

    public void Configure(EntityTypeBuilder<Region> builder)
    {
        builder.HasKey(e => e.Id).HasName("regions_pk");
        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        builder.ToTable("regions");


        builder.OwnsOne(e => e.Name, e => e.ToJson("name"));

        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");

        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");

        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");

        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");
    }
}
