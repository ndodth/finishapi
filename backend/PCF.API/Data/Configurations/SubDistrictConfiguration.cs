using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.API.Models;

namespace PCF.API.Data.Configurations;

public class SubDistrictConfiguration : IEntityTypeConfiguration<SubDistrict>
{
    public void Configure(EntityTypeBuilder<SubDistrict> builder)
    {
        builder.ToTable("sub_district");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(s => s.DistrictId)
            .HasColumnName("district_id")
            .IsRequired();

        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");

        builder.Property(s => s.Postcode)
            .HasColumnName("postcode")
            .HasMaxLength(10);

        // Relationships
        builder.HasOne(s => s.District)
            .WithMany(d => d.SubDistricts)
            .HasForeignKey(s => s.DistrictId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(s => s.DistrictId)
            .HasDatabaseName("ix_sub_district_district_id");

        builder.HasIndex(s => s.Postcode)
            .HasDatabaseName("ix_sub_district_postcode");
    }
}
