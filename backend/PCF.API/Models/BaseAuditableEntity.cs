using System.ComponentModel.DataAnnotations.Schema;

namespace PCF.API.Models;

/// <summary>
/// Base class for entities with audit fields
/// </summary>
public abstract class BaseAuditableEntity : BaseEntity
{
    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    [Column("active")]
    public bool Active { get; set; } = true;
}
