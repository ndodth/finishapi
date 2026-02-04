namespace PCF.API.Models;

/// <summary>
/// Base class for entities with timestamp tracking
/// - CreatedAt: Always populated (all entities)
/// - UpdatedAt: Optional, used by mutable business entities (UOM, Warehouse, Product, Orders, etc.)
///   Auth/audit entities (Permission, RefreshToken, LoginSession, AuditLog, LoginHistory) don't use UpdatedAt
/// Column mapping configured via Fluent API in DbContext
/// </summary>
public abstract class BaseTimestampEntity : BaseEntity
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
