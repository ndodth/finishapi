using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace PCF.API.Models;

[Table("geographies")]
public class Geography : IEntityTypeConfiguration<Geography>
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name", TypeName = "jsonb")]
    public MultiLangString Name { get; set; } = null!;

    // Navigation properties
    public virtual ICollection<Province> Provinces { get; set; } = new List<Province>();
     public void Configure(EntityTypeBuilder<Geography> builder)
    {
        builder.ToTable("geographies");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        //uilder.OwnsOne(e => e.Name, e => e.ToJson("name"));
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
