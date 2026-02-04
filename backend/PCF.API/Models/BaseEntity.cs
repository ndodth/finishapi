using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCF.API.Models;

/// <summary>
/// Base class for all entities in the domain
/// </summary>
public abstract class BaseEntity
{
    [Column("id")]
    [Key]
    public string Id { get; set; } = null!; // null! tells EF Core this will be set by database trigger
}
