using System.ComponentModel.DataAnnotations;

namespace PCF.API.Models;

/// <summary>
/// Product UOM relationship - defines unit conversion ratios and selling preferences
/// </summary>
public class ProductUOM : BaseTimestampEntity
{
    [MaxLength(64)]
    public string ProductId { get; set; } = null!;
    [MaxLength(64)]
    public string UomId { get; set; } = null!;
    public decimal RatioToBase { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsDefaultSell { get; set; } = false;
    [MaxLength(256)]
    public string? Note { get; set; }

    // Foreign Keys
    public virtual Product Product { get; set; } = null!;
    public virtual UOM UOM { get; set; } = null!;
}
