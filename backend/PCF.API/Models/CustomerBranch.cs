using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// สาขาของลูกค้า - ข้อมูลสาขาของลูกค้าและเงื่อนไขการค้า
/// </summary>
public class CustomerBranch : IEntityTypeConfiguration<CustomerBranch>
{
    public string Id { get; set; } = null!;

    public string CustomerId { get; set; } = null!;

    public string Code { get; set; } = null!;

    public MultiLangString Name { get; set; } = null!;

    public string? TaxId { get; set; }

    public string? CustomerType { get; set; }

    public decimal? CreditLimit { get; set; }

    public string? PaymentTerms { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? ContactPerson { get; set; }

    public bool Active { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public int? ProvinceId { get; set; }
    public int? DistrictId { get; set; }
    public int? SubDistrictId { get; set; }
    public string? Zipcode { get; set; }
    
    [Column("geography_id")]
    [MaxLength(64)]
    public int? GeographyId { get; set; }
    [ForeignKey(nameof(GeographyId))]
    public virtual Geography? Geography { get; set; }
    
    [Column("region")]
    [MaxLength(64)]
    public string? Region { get; set; }

    public virtual Customer Customer { get; set; } = null!;

    public void Configure(EntityTypeBuilder<CustomerBranch> builder)
    {
        builder.HasKey(e => e.Id).HasName("customer_branchs_pk");

        builder.ToTable("customer_branchs", tb => tb.HasComment("สาขาของลูกค้า - ข้อมูลสาขาของลูกค้าและเงื่อนไขการค้า"));

        builder.HasIndex(e => e.Code, "customer_branchs_code_uq").IsUnique();
        builder.HasIndex(x => x.CustomerId).HasDatabaseName("idx_customer_branch_customer_id");
        builder.HasIndex(x => x.Active).HasDatabaseName("idx_customer_branch_active");

        builder.Property(x => x.Id)
            .HasMaxLength(64)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(e => e.CustomerId)
            .HasMaxLength(64)
            .HasColumnName("customer_id");

        // builder.HasOne(e => e.Product)
        //     .WithMany(p => p.ProductSkus) // Assuming Product has a collection of ProductSkus, but not specified
        //     .HasForeignKey(e => e.ProductId)
        //     .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Customer)
            .WithMany(x => x.CustomerBranches)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("customer_branchs_customers_fk");

        builder.Property(e => e.Code)
            .HasMaxLength(64)
            .HasColumnName("code");

        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));

        builder.Property(e => e.CustomerType)
            .HasMaxLength(32)
            .HasColumnName("customer_type");
        builder.Property(e => e.Email)
            .HasMaxLength(256)
            .HasColumnName("email");
        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");
        builder.Property(e => e.PaymentTerms)
            .HasMaxLength(256)
            .HasColumnName("payment_terms");
        builder.Property(e => e.Phone)
            .HasMaxLength(20)
            .HasColumnName("phone");
        builder.Property(e => e.TaxId)
            .HasMaxLength(32)
            .HasColumnName("tax_id");

        builder.Property(e => e.CustomerType)
            .HasMaxLength(32)
            .HasColumnName("customer_type");

        builder.Property(e => e.CreditLimit)
            .HasPrecision(18, 2)
            .HasColumnName("credit_limit");

        builder.Property(e => e.PaymentTerms)
            .HasMaxLength(256)
            .HasColumnName("payment_terms");

        builder.Property(e => e.Phone)
            .HasMaxLength(20)
            .HasColumnName("phone");

        builder.Property(e => e.Email)
            .HasMaxLength(256)
            .HasColumnName("email");

        builder.Property(x => x.ContactPerson)
            .HasMaxLength(128)
            .HasColumnName("contact_person");

        builder.Property(x => x.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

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

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.Property(x => x.ProvinceId)
            .HasColumnName("province_id");

        builder.Property(x => x.DistrictId)
            .HasColumnName("district_id");

        builder.Property(x => x.SubDistrictId)
            .HasColumnName("sub_district_id");

        builder.Property(x => x.Zipcode)
            .HasMaxLength(10)
            .HasColumnName("zipcode");
    }
}
