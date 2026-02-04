
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

[Table("product_skus")]
public class ProductSku : BaseAuditableEntity, IEntityTypeConfiguration<ProductSku>
{
    [Column("product_id")] 
    [MaxLength(64)]
    public string ProductId { get; set; } = null!;
    
    
    public MultiLangString? Description { get; set; }
    
    [MaxLength(255)]
    [Column("image_path")]
    public string? ImagePath { get; set; }

    public virtual Product Product { get; set; } = null!;

    [Column("name", TypeName = "jsonb")]
    public MultiLangString Name { get; set; } = new();

    [Column("sku_code")] 
    public string SkuCode { get; set; } = null!;

    [Column("barcode")]
    public string Barcode { get; set; } = null!;

    [Column("product_type")]
    public string ProductType { get; set; } = "FINISHED_GOOD";

    [Column("variant_attributes", TypeName = "jsonb")]
    public JsonDocument? VariantAttributes { get; set; }

    [Column("uom_id")]
    [MaxLength(64)]
    public string UomId { get; set; } = null!;
    public virtual UOM Uom { get; set; } = null!;

    [Column("is_purchasable")]
    public bool IsPurchasable { get; set; }

    [Column("is_producible")]
    public bool IsProducible { get; set; }

    [Column("is_sellable")]
    public bool IsSellable { get; set; }

    [Column("is_stockable")]
    public bool IsStockable { get; set; }

    [Column("standard_cost", TypeName = "numeric(18,4)")]
    public decimal? StandardCost { get; set; }

    [Column("selling_price", TypeName = "numeric(18,4)")]
    public decimal? SellingPrice { get; set; }

    [Column("purchase_price", TypeName = "numeric(18,4)")]
    public decimal? PurchasePrice { get; set; }

    [Column("min_order_qty", TypeName = "numeric(18,3)")]
    public decimal? MinOrderQty { get; set; }

    [Column("reorder_point", TypeName = "numeric(18,3)")]
    public decimal? ReorderPoint { get; set; }

    [Column("production_lead_time")]
    public int ProductionLeadTime { get; set; }

    [Column("shelf_life_days")]
    public int? ShelfLifeDays { get; set; }

    [Column("created_by")]
    [MaxLength(64)]
    public string? CreatedBy { get; set; }
    [ForeignKey("CreatedBy")]
    public User? CreatedByUser { get; set; }

    [Column("updated_by")]
    [MaxLength(64)]
    public string? UpdatedBy { get; set; }
    [ForeignKey("UpdatedBy")]
    public User? UpdatedByUser { get; set; }
    
    [Column("delete_at")]
    public DateTime? DeleteAt { get; set; }
    public virtual ICollection<Bom> Boms { get; set; } = new List<Bom>();
    public virtual ICollection<SupplierProduct> SupplierProducts { get; set; } = new List<SupplierProduct>();
    
    public virtual ICollection<ProductSkuUom> ProductSkuUoms { get; set; } = new List<ProductSkuUom>();

    public void Configure(EntityTypeBuilder<ProductSku> builder)
    {
        // BaseEntity
        builder.Property(e => e.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        // BaseAuditableEntity
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .ValueGeneratedOnAddOrUpdate();
        
        builder.Property(e => e.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        // ProductSku
        builder.Property(e => e.ProductId).HasColumnName("product_id").IsRequired();
        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");
        
        builder.Property(d => d.Description)
            .HasColumnName("description")
            .HasColumnType("jsonb");
        
        // builder.Property(e => e.Name).HasColumnName("name").HasColumnType("jsonb").IsRequired();
        builder.Property(e => e.SkuCode).HasColumnName("sku_code").HasMaxLength(64).IsRequired();
        builder.Property(e => e.Barcode).HasColumnName("barcode").HasMaxLength(64).IsRequired();
        builder.Property(e => e.ProductType).HasColumnName("product_type").HasMaxLength(64).HasDefaultValue("FINISHED_GOOD").IsRequired();
        // builder.Property(e => e.VariantAttributes).HasColumnName("variant_attributes").HasColumnType("jsonb");
        //builder.OwnsOne(e => e.VariantAttributes, e => e.ToJson("variant_attributes"));
        builder.Property(e => e.VariantAttributes)
            .HasColumnName("variant_attributes")
            .HasColumnType("jsonb");
        builder.Property(e => e.UomId).HasColumnName("uom_id").IsRequired();
        builder.Property(e => e.IsPurchasable).HasColumnName("is_purchasable").HasDefaultValue(false).IsRequired();
        builder.Property(e => e.IsProducible).HasColumnName("is_producible").HasDefaultValue(false).IsRequired();
        builder.Property(e => e.IsSellable).HasColumnName("is_sellable").HasDefaultValue(false).IsRequired();
        builder.Property(e => e.IsStockable).HasColumnName("is_stockable").HasDefaultValue(false).IsRequired();
        builder.Property(e => e.StandardCost).HasColumnName("standard_cost").HasColumnType("numeric(18,4)");
        builder.Property(e => e.SellingPrice).HasColumnName("selling_price").HasColumnType("numeric(18,4)");
        builder.Property(e => e.PurchasePrice).HasColumnName("purchase_price").HasColumnType("numeric(18,4)");
        builder.Property(e => e.MinOrderQty).HasColumnName("min_order_qty").HasColumnType("numeric(18,3)");
        builder.Property(e => e.ReorderPoint).HasColumnName("reorder_point").HasColumnType("numeric(18,3)");
        builder.Property(e => e.ProductionLeadTime).HasColumnName("production_lead_time").HasDefaultValue(0);
        builder.Property(e => e.ShelfLifeDays).HasColumnName("shelf_life_days");
        builder.Property(e => e.CreatedBy).HasColumnName("created_by");
        builder.Property(e => e.UpdatedBy).HasColumnName("updated_by");

        // Relationships
        builder.HasOne(e => e.Product)
            .WithMany(p => p.ProductSkus) // Assuming Product has a collection of ProductSkus, but not specified
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Uom)
            .WithMany() // Assuming UOM has a collection of ProductSkus, but not specified
            .HasForeignKey(e => e.UomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(e => e.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.UpdatedByUser)
            .WithMany()
            .HasForeignKey(e => e.UpdatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(e => e.SkuCode).IsUnique();
        builder.HasIndex(e => e.Barcode).IsUnique();
    }
}
