namespace PCF.API.Modules.CustomerPriceList.Dtos;

public class CustomerPriceListDto
{
    public string? Id { get; set; }

    public string CustomerId { get; set; } = string.Empty;

    public string PriceListId { get; set; } = string.Empty;

    public bool Active { get; set; } = true;
}
