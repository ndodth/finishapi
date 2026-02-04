using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PCF.API.Models;

/// <summary>
/// Audit Logs - บันทึกการทำงานทั้งหมดในระบบ
/// </summary>
[Table("audit_logs")]
public class AuditLog : BaseTimestampEntity, IUserTracking, IAuditTrail, IEntityTypeConfiguration<AuditLog>
{
    // IUserTracking implementation
    [MaxLength(64)]
    public string? UserId { get; set; }
    [MaxLength(64)]
    public string? Username { get; set; }

    // IAuditTrail implementation
    [MaxLength(45)]
    public string? IpAddress { get; set; }
    [MaxLength(255)]
    public string? UserAgent { get; set; }

    [NotMapped]
    public string? DeviceInfo { get; set; }

    [NotMapped]
    public new DateTime? UpdatedAt { get; set; }

    [Column("action")]
    [MaxLength(64)]
    [Required]
    public string Action { get; set; } = null!;

    [Column("resource")]
    [MaxLength(64)]
    [Required]
    public string Resource { get; set; } = null!;

    [Column("resource_id")]
    [MaxLength(64)]
    public string? ResourceId { get; set; }

    [Column("operation")]
    [MaxLength(16)]
    [Required]
    public string Operation { get; set; } = null!;

    [Column("old_values", TypeName = "jsonb")]
    public string? OldValuesJson { get; set; }

    [Column("new_values", TypeName = "jsonb")]
    public string? NewValuesJson { get; set; }

    // Navigation Properties
    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }

    // Computed Properties for JSON parsing
    [NotMapped]
    public Dictionary<string, object>? OldValues
    {
        get => string.IsNullOrEmpty(OldValuesJson)
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, object>>(OldValuesJson);
        set => OldValuesJson = value == null
            ? null
            : JsonSerializer.Serialize(value);
    }

    [NotMapped]
    public Dictionary<string, object>? NewValues
    {
        get => string.IsNullOrEmpty(NewValuesJson)
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, object>>(NewValuesJson);
        set => NewValuesJson = value == null
            ? null
            : JsonSerializer.Serialize(value);
    }

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(al => al.Id)
            .HasColumnType("character varying")
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(al => al.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(al => al.UserId)
            .HasColumnName("user_id");

        builder.Property(al => al.Username)
            .HasColumnName("username")
            .HasMaxLength(64);

        builder.Property(al => al.Action)
            .HasColumnName("action")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(al => al.Resource)
            .HasColumnName("resource")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(al => al.ResourceId)
            .HasColumnName("resource_id");

        builder.Property(al => al.Operation)
            .HasColumnName("operation")
            .HasMaxLength(16)
            .IsRequired();
        
        //builder.OwnsOne(e => e.OldValuesJson, e => e.ToJson("old_values"));
        builder.Property(al => al.OldValuesJson)
            .HasColumnName("old_values")
            .HasColumnType("jsonb");
        //
        // builder.Property(al => al.NewValuesJson)
        //     .HasColumnName("new_values")
        //     .HasColumnType("jsonb");
        //builder.OwnsOne(e => e.NewValuesJson, e => e.ToJson("new_values"));
        builder.Property(al => al.NewValuesJson)
            .HasColumnName("new_values")
            .HasColumnType("jsonb");
        builder.Property(al => al.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(45);

        builder.Property(al => al.UserAgent)
            .HasColumnName("user_agent");

        builder.Ignore(al => al.DeviceInfo);
        builder.Ignore(al => al.UpdatedAt);
        builder.Ignore(al => al.OldValues);
        builder.Ignore(al => al.NewValues);

        builder.HasIndex(al => al.UserId);
        builder.HasIndex(al => al.Resource);
        builder.HasIndex(al => al.CreatedAt);
    }
}

/// <summary>
/// Audit Operation Types
/// </summary>
public static class AuditOperation
{
    public const string Create = "CREATE";
    public const string Read = "READ";
    public const string Update = "UPDATE";
    public const string Delete = "DELETE";
    public const string Login = "LOGIN";
    public const string Logout = "LOGOUT";
    public const string PermissionDenied = "PERMISSION_DENIED";
}