using PCF.API.Models;

namespace PCF.API.Models;

/// <summary>
/// Location entity - represents a physical location with timezone and coordinates
/// </summary>
public class Location : BaseAuditableEntity
{
    public string Code { get; set; }  = null!;
    public string Name { get; set; }  = null!;
    public string? Description { get; set; }
    public string Tz { get; set; } = "Asia/Bangkok";
    public decimal? Lat { get; set; }
    public decimal? Lng { get; set; }

    // Navigation properties
    public virtual ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
}
