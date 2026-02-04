using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCF.API.Models;

namespace PCF.API.Data.Configurations;

public class GeographyConfiguration : IEntityTypeConfiguration<Geography>
{
    public void Configure(EntityTypeBuilder<Geography> builder)
    {
        builder.ToTable("geographies");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");

        // Relationship: Geography -> Provinces (1:N)
        builder.HasMany(g => g.Provinces)
            .WithOne(p => p.Geography)
            .HasForeignKey(p => p.GeographyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
