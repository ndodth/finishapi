using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCF.API.Models;

/// <summary>
/// Interface for entities that track which user performed an action
/// Used by: RefreshToken, LoginSession, AuditLog, LoginHistory
/// </summary>
public interface IUserTracking
{
    /// <summary>
    /// User ID who performed the action (Foreign Key to users table)
    /// </summary>
    [Column("user_id")]
    string? UserId { get; set; }

    /// <summary>
    /// Username (denormalized for performance and historical tracking)
    /// Useful when user is deleted but we still need to know who performed the action
    /// </summary>
    [Column("username")]
    [MaxLength(64)]
    string? Username { get; set; }
}
