using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace PCF.API.Models;

[Table("province")]
public class Province : IEntityTypeConfiguration<Province>
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    public MultiLangString Name { get; set; } = null!;

    [Column("geography_id")]
    public int? GeographyId { get; set; }

    // Navigation properties
    [ForeignKey(nameof(GeographyId))]
    public virtual Geography? Geography { get; set; }
    public virtual ICollection<District> Districts { get; set; } = new List<District>();
    public virtual ICollection<CustomerBranch> CustomerBranches { get; set; } = new List<CustomerBranch>();

    public void Configure(EntityTypeBuilder<Province> builder)
    {
        builder.ToTable("province");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

       builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");
   
        builder.Property(p => p.GeographyId)
            .HasColumnName("geography_id");

        // Indexes
 
        builder.HasIndex(p => p.GeographyId)
            .HasDatabaseName("ix_province_geography_id");
    }
}
