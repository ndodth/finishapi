using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore.Metadata;

namespace PCF.API.Models;

/// <summary>
/// ผู้จำหน่าย - ข้อมูลผู้จำหน่ายและเงื่อนไขการซื้อ
/// </summary>
[Table("suppliers")]
public class Supplier : BaseAuditableEntity, IEntityTypeConfiguration<Supplier>
{
    [Required]
    [Column("code")]
    [MaxLength(64)]
    public string Code { get; set; } = null!;

    [Required]
    [Column("name", TypeName = "jsonb")]
    public MultiLangString Name { get; set; } = null!;
    
    [Column("supplier_type")]
    [MaxLength(32)]
    public string? SupplierType { get; set; }

    [Column("contact_person")]
    [MaxLength(128)]
    public string? ContactPerson { get; set; }

    [Column("contact_phone")]
    [MaxLength(64)]
    public string? ContactPhone { get; set; }

    [Column("contact_email")]
    [MaxLength(256)]
    public string? ContactEmail { get; set; }

    [Column("address", TypeName = "text")]
    public string? Address { get; set; }

    [Column("tax_id")]
    [MaxLength(64)]
    public string? TaxId { get; set; }

    [Column("payment_terms")]
    [MaxLength(64)]
    public string? PaymentTerms { get; set; }

    [Column("currency")]
    [MaxLength(8)]
    public string? Currency { get; set; } = "THB";

    [Column("rating", TypeName = "numeric(3,2)")]
    public decimal? Rating { get; set; }

    [Column("notes", TypeName = "text")]
    public string? Notes { get; set; }

    [Column("created_by")]
    [MaxLength(64)]
    public string? CreatedBy { get; set; }

    [Column("updated_by")]
    [MaxLength(64)]
    public string? UpdatedBy { get; set; }
    
    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();

    public virtual ICollection<SupplierProduct> SupplierProducts { get; set; } = new List<SupplierProduct>();

    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.HasKey(e => e.Id).HasName("suppliers_pk");

        builder.ToTable("suppliers", tb => tb.HasComment("ผู้จำหน่าย - ข้อมูลผู้จำหน่ายและเงื่อนไขการซื้อ"));

        builder.HasIndex(e => e.Active, "idx_suppliers_active");

        builder.HasIndex(e => e.Code, "idx_suppliers_code");

        builder.HasIndex(e => e.ContactEmail, "idx_suppliers_contact_email");

        builder.HasIndex(e => e.CreatedBy, "idx_suppliers_created_by");

        builder.HasIndex(e => e.SupplierType, "idx_suppliers_type");

        builder.HasIndex(e => e.UpdatedBy, "idx_suppliers_updated_by");

        builder.HasIndex(e => e.Code, "suppliers_code_uq").IsUnique();

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
        builder.Property(e => e.Active)
            .HasDefaultValue(true)
            .HasColumnName("active");
        builder.Property(e => e.Address).HasColumnName("address");
        builder.Property(e => e.Code)
            .HasMaxLength(64)
            .HasColumnName("code");
        builder.Property(e => e.ContactEmail)
            .HasMaxLength(256)
            .HasColumnName("contact_email");
        builder.Property(e => e.ContactPerson)
            .HasMaxLength(128)
            .HasColumnName("contact_person");
        builder.Property(e => e.ContactPhone)
            .HasMaxLength(64)
            .HasColumnName("contact_phone");
        builder.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        builder.Property(e => e.CreatedBy)
            .HasMaxLength(64)
            .HasColumnName("created_by");
        builder.Property(e => e.Currency)
            .HasMaxLength(8)
            .HasDefaultValueSql("'THB'::character varying")
            .HasColumnName("currency");
        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.PaymentTerms)
            .HasMaxLength(64)
            .HasColumnName("payment_terms");
        builder.Property(e => e.Rating)
            .HasPrecision(3, 2)
            .HasComment("Rating ของผู้จำหน่าย จาก 0.00 - 5.00")
            .HasColumnName("rating");
        builder.Property(e => e.SupplierType)
            .HasMaxLength(32)
            .HasComment("RAW_MATERIAL, PACKAGING, SERVICE, etc.")
            .HasColumnName("supplier_type");
        builder.Property(e => e.TaxId)
            .HasMaxLength(64)
            .HasColumnName("tax_id");
        builder.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(64)
            .HasColumnName("updated_by");
    }
}