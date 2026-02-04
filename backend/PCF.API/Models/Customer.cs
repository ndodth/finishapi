using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// ลูกค้า - ข้อมูลลูกค้าและเงื่อนไขการค้า
/// </summary>
public class Customer : IEntityTypeConfiguration<Customer>
{
    public string Id { get; set; } = null!;

    public string Code { get; set; } = null!;

    public MultiLangString Name { get; set; } = null!;

    public bool Active { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }
    [Column("delete_at")]
    public DateTime? DeletedAt { get; set; }

    [Column("tax_id")]
    [MaxLength(32)]
    public string? TaxId { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();
    
    public virtual ICollection<CustomerBranch> CustomerBranches { get; set; } = new List<CustomerBranch>();

    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(e => e.Id).HasName("customers_pk");

        builder.ToTable("customers", tb => tb.HasComment("ลูกค้า - ข้อมูลลูกค้าและเงื่อนไขการค้า"));

        builder.HasIndex(e => e.Code, "customers_code_uq").IsUnique();

        builder.HasIndex(e => e.Active, "idx_customers_active");

        builder.HasIndex(e => e.Code, "idx_customers_code");

        builder.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()"); 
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
    }
}