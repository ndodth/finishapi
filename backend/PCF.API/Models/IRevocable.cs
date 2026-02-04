using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCF.API.Models;

/// <summary>
/// Interface for entities that can be revoked (invalidated before expiration)
/// Used by: RefreshToken
/// </summary>
public interface IRevocable
{
    /// <summary>
    /// Timestamp when the entity was revoked (UTC)
    /// </summary>
    [Column("revoked_at")]
    DateTime? RevokedAt { get; set; }

    /// <summary>
    /// IP address from which the revocation occurred
    /// </summary>
    [Column("revoked_by_ip")]
    [MaxLength(45)]
    string? RevokedByIp { get; set; }

    /// <summary>
    /// Check if the entity has been revoked
    /// </summary>
    [NotMapped]
    bool IsRevoked => RevokedAt != null;
}
