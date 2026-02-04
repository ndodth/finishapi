using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Modules.Purchase.Dtos;

public class PaginatedPurchaseResponseDto
{
    public IEnumerable<PurchaseDto> Data { get; set; } = new List<PurchaseDto>();
    public Pagination Pagination { get; set; } = null!;
}
