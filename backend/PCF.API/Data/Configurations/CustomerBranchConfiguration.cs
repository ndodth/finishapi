using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.API.Models;

namespace PCF.API.Data.Configurations;

public class CustomerBranchConfiguration : IEntityTypeConfiguration<CustomerBranch>
{
    public void Configure(EntityTypeBuilder<CustomerBranch> builder)
    {
        builder.ToTable("customer_branch");

        // Primary Key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        // Foreign Key: CustomerId -> Customer
        builder.HasOne(x => x.Customer)
       .WithMany() // Customer สามารถมีหลาย Branch
       .HasForeignKey(x => x.CustomerId)
       .OnDelete(DeleteBehavior.Cascade)
       .HasConstraintName("customer_branchs_customers_fk");
        // Indexes
        builder.HasIndex(x => x.CustomerId)
            .HasDatabaseName("idx_customer_branch_customer_id");

        builder.HasIndex(x => x.Active)
            .HasDatabaseName("idx_customer_branch_active");

        // Columns
        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");

        builder.Property(x => x.Active)
            .HasColumnName("active")
            .HasDefaultValue(true);

        builder.Property(x => x.ContactPerson)
            .HasColumnName("contact_person");

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.Property(x => x.ProvinceId)
            .HasColumnName("province_id");

        builder.Property(x => x.DistrictId)
            .HasColumnName("district_id");

        builder.Property(x => x.SubDistrictId)
            .HasColumnName("sub_district_id");
    }
}
