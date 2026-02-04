using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// District - อำเภอ
/// </summary>
[Table("district")]
public class District : IEntityTypeConfiguration<District>
{
    /// <summary>
    /// รหัสอำเภอ
    /// </summary>
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>
    /// รหัสจังหวัด (Foreign Key)
    /// </summary>
    [Required]
    [Column("province_id")]
    public int ProvinceId { get; set; }

    /// <summary>
    /// ชื่ออำเภอ (JSONB)
    /// </summary>
    public MultiLangString Name { get; set; } = null!;

    // Navigation Properties
    /// <summary>
    /// รายการตำบลในอำเภอนี้
    /// </summary>
    public virtual ICollection<SubDistrict> SubDistricts { get; set; } = new List<SubDistrict>();

    public void Configure(EntityTypeBuilder<District> builder)
    {
        builder.ToTable("district");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.ProvinceId)
            .HasColumnName("province_id")
            .IsRequired();

        //builder.OwnsOne(e => e.Name, e => e.ToJson("name"));
        builder.Property(d => d.Name)
            .HasColumnName("name")
            .HasColumnType("jsonb");
        // Relationships
        builder.HasMany(d => d.SubDistricts)
            .WithOne(s => s.District)
            .HasForeignKey(s => s.DistrictId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(d => d.ProvinceId)
            .HasDatabaseName("ix_district_province_id");
    }
}

