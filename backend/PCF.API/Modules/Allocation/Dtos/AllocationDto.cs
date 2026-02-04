namespace PCF.API.Modules.Allocation.Dtos;

public class AllocationDto
{
    public string? Id { get; set; }

    public string RoundId { get; set; } = string.Empty;

    public string CustomerId { get; set; } = string.Empty;

    public string ProductId { get; set; } = string.Empty;

    public decimal QtyBase { get; set; }
        = 0;
}
