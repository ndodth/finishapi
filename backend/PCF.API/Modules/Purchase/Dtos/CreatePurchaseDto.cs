
using System.ComponentModel.DataAnnotations;

namespace PCF.API.Modules.Purchase.Dtos;

public class CreatePurchaseDto
{
    [Required]
    [StringLength(64)]
    public string PoId { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string ProductId { get; set; } = string.Empty;

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Value must be a positive integer (>= 1).")]
    public int Qty { get; set; }

    [Required]
    [StringLength(64)]
    public string UomId { get; set; } = string.Empty;

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Value must be a positive integer (>= 1).")]
    public int UnitCost { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Value must be a positive integer (>= 1).")]
    public int LineCost { get; set; }
    
    public bool Active { get; set; } = true;
}
