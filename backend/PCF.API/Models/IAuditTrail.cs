using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCF.API.Models;

/// <summary>
/// Interface for entities that track audit trail information (IP address, User-Agent, Device info)
/// Used by: RefreshToken, LoginSession, AuditLog, LoginHistory
/// </summary>
public interface IAuditTrail
{
    /// <summary>
    /// IP address where the action originated (IPv4 or IPv6)
    /// </summary>
    [Column("ip_address")]
    [MaxLength(45)]
    string? IpAddress { get; set; }

    /// <summary>
    /// User-Agent string from HTTP request header
    /// </summary>
    [Column("user_agent")]
    string? UserAgent { get; set; }

    /// <summary>
    /// Parsed device information (e.g., "macOS - Chrome", "iPhone - Safari")
    /// </summary>
    [Column("device_info")]
    string? DeviceInfo { get; set; }
}
