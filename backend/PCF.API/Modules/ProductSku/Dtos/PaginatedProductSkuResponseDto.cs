
using PCF.API.Modules.GlobalDto.cs;
using System.Collections.Generic;

namespace PCF.API.Modules.ProductSku.Dtos;

public class PaginatedProductSkuResponseDto
{
    public IEnumerable<ProductSkuDto> Data { get; set; } = new List<ProductSkuDto>();
    public Pagination Pagination { get; set; } = null!;
}
