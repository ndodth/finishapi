using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// Product entity - represents a product in the system
/// </summary>
[Table("products")]
public class Product : BaseAuditableEntity, IEntityTypeConfiguration<Product>
{
    [Column("code")]
    [MaxLength(64)]
    [Required]
    public string Code { get; set; }  = null!;

    // [Column("sku_code")]
    // [MaxLength(64)]
    // public string? SkuCode { get; set; }
    //
    // [Column("bar_code")]
    // [MaxLength(64)]
    // public string? BarCode { get; set; }
    [Column("type")]
    [MaxLength(30)]
    public string? Type { get; set; }

    [Column("name")]
    [Required]
    public MultiLangString Name { get; set; }  = null!;

    [Column("description")]
    public MultiLangString? Description { get; set; }
    
    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    // [Column("base_uom_id")]
    // [MaxLength(256)]
    // [Required]
    // public string BaseUomId { get; set; } = null!;

    // Foreign Keys
    // public virtual UOM BaseUom { get; set; } = null!;

    // Navigation properties
    // public virtual ICollection<ProductUOM> ProductUoMs { get; set; } = new List<ProductUOM>();
    // public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();
    // public virtual ICollection<PurchaseOrderLine> PurchaseOrderLines { get; set; } = new List<PurchaseOrderLine>();
    // public virtual ICollection<StockLot> StockLots { get; set; } = new List<StockLot>();
    // public virtual ICollection<StockMove> StockMoves { get; set; } = new List<StockMove>();
    // public virtual ICollection<SupplierProduct> SupplierProducts { get; set; } = new List<SupplierProduct>();

    public virtual ICollection<ProductSku> ProductSkus { get; set; } = [];

    public void Configure(EntityTypeBuilder<Product> builder)
    {
        // --- From BaseEntityConfig ---
        builder.Property(e => e.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // --- From BaseAuditableEntityConfig ---
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedOnAddOrUpdate();
        
        builder.Property(e => e.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        // --- From ProductConfig ---
        builder.Property(p => p.Code)
            .HasColumnName("code")
            .HasMaxLength(64)
            .IsRequired();

        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");

        builder.OwnsOne(e => e.Description, e => e.ToJson("description"));

        // builder.Property(p => p.SkuCode)
        //     .HasColumnName("sku_code")
        //     .HasMaxLength(64);
        //
        // builder.Property(p => p.BarCode)
        //     .HasColumnName("bar_code")
        //     .HasMaxLength(64);
        //
        // builder.Property(p => p.BaseUomId)
        //     .HasColumnName("base_uom_id")
        //     .IsRequired();

        // Relationships
        // builder.HasOne(p => p.BaseUom)
        //     .WithMany(u => u.ProductsBase)
        //     .HasForeignKey(p => p.BaseUomId)
        //     .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(p => p.Code)
            .IsUnique();

        // builder.HasIndex(p => p.BaseUomId);
    }
}