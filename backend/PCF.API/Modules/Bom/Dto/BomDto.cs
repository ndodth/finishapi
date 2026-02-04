using PCF.API.Models;

namespace PCF.API.Modules.Bom.Dto;

public class GetBomByProductSkuIdDto
{
    public string Id { get; set; } = "";
    public MultiLangString Name { get; set; } = new();
    public IEnumerable<BomLineDto> BomLines { get; set; } = [];

}

public class SaveBomDto : GetBomByProductSkuIdDto
{
    public string? BomType { get; set; } = "PRODUCTION";
}

public class BomDto
{
    public string Id { get; set; } = "";
    public string Status { get; set; } = "DRAFT";
    public DateTime? EffectiveDate { get; set; }
    public DateTime? ExpireDate { get; set; }
    public string BomType { get; set; } = "PRODUCTION";
    public string? Note { get; set; }
    public IEnumerable<BomLineDto> BomLines { get; set; } = [];
}


public class BomLineDto
{
    public string Id { get; set; } = "";
    public string MaterialId { get; set; } = "";
    public MultiLangString MaterialName { get; set; } = new();
    public string UomId { get; set; } = "";
    public MultiLangString UomName { get; set; } = new();
    public decimal Quantity { get; set; }
    public int Seq { get; set; }
    public decimal? ScrapFactor { get; set; }
    public string? Note { get; set; }
    public decimal? MinQuantity { get; set; }
}
