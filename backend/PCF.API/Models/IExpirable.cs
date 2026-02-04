using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCF.API.Models;

/// <summary>
/// Interface for entities that have an expiration date
/// Used by: RefreshToken, LoginSession
/// </summary>
public interface IExpirable
{
    /// <summary>
    /// Expiration timestamp (UTC)
    /// </summary>
    [Column("expires_at")]
    [Required]
    DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Check if the entity has expired
    /// </summary>
    [NotMapped]
    bool IsExpired => DateTime.UtcNow >= ExpiresAt;
}
