using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// Sub District - ตำบล
/// </summary>
[Table("sub_district")]
public class SubDistrict : IEntityTypeConfiguration<SubDistrict>
{
    /// <summary>
    /// รหัสตำบล
    /// </summary>
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>
    /// รหัสอำเภอ (Foreign Key)
    /// </summary>
    [Required]
    [Column("district_id")]
    public int DistrictId { get; set; }

    /// <summary>
    /// ชื่อตำบล (JSONB)
    /// </summary>
    public MultiLangString Name { get; set; } = null!;

    /// <summary>
    /// รหัสไปรษณีย์
    /// </summary>
    [Column("postcode")]
    [MaxLength(10)]
    public string? Postcode { get; set; }

    // Navigation Properties
    /// <summary>
    /// ข้อมูลอำเภอ
    /// </summary>
    [ForeignKey("DistrictId")]
    public virtual District? District { get; set; }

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
