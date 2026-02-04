using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// Unit of Measure (UOM) entity
/// </summary>
[Table("uoms")]
public class UOM : BaseTimestampEntity, IEntityTypeConfiguration<UOM>
{
    [Column("code")]
    [MaxLength(64)]
    [Required]
    public string Code { get; set; }  = null!;

    [Column("name")]
    [MaxLength(256)]
    [Required]
    public MultiLangString Name { get; set; }  = null!;

    // Navigation properties
    // public virtual ICollection<Product> ProductsBase { get; set; } = new List<Product>();
    // public virtual ICollection<ProductUOM> ProductUOMs { get; set; } = new List<ProductUOM>();
    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();
    public virtual ICollection<PurchaseOrderLine> PurchaseOrderLines { get; set; } = new List<PurchaseOrderLine>();
    public virtual ICollection<StockLot> StockLots { get; set; } = new List<StockLot>();
    public virtual ICollection<SupplierProduct> SupplierProducts { get; set; } = new List<SupplierProduct>();

    public void Configure(EntityTypeBuilder<UOM> builder)
    {
        // --- From BaseEntityConfig ---
        builder.Property(e => e.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // --- From BaseTimestampEntityConfig ---
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedOnAddOrUpdate();

        // --- From UomConfig ---
        builder.Property(u => u.Code)
            .HasColumnName("code")
            .HasMaxLength(64)
            .IsRequired();

        // builder.Property(u => u.Name)
        //     .HasColumnName("name")
        //     .HasMaxLength(256)
        //     .IsRequired();
        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");

        // Indexes
        builder.HasIndex(u => u.Code)
            .IsUnique();
    }
}