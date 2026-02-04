namespace PCF.API.Modules.Production.Dtos;

public class ProductionDto
{
    public int Id { get; set; }
    public DateTime ProductionDate { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public int UserId { get; set; }
    public int? CustomerBranchId { get; set; }
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public List<ProductionSourceMaterialDto> SourceMaterials { get; set; } = new();
    public List<ProductionOutputDto> Outputs { get; set; } = new();
}

public class ProductionSourceMaterialDto
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Lot { get; set; } = string.Empty;
    public decimal QtyUsed { get; set; }
}

public class ProductionOutputDto
{
    public int Id { get; set; }
    public string PackSku { get; set; } = string.Empty;
    public int UnitsPerPack { get; set; }
    public int PacksProduced { get; set; }
    public decimal Waste { get; set; }
}

public class CreateProductionDto
{
    public DateTime ProductionDate { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public int UserId { get; set; }
    public int? CustomerBranchId { get; set; }
    public string? Remark { get; set; }
    public List<CreateProductionSourceMaterialDto> SourceMaterials { get; set; } = new();
    public List<CreateProductionOutputDto> Outputs { get; set; } = new();
}

public class CreateProductionSourceMaterialDto
{
    public string Sku { get; set; } = string.Empty;
    public string Lot { get; set; } = string.Empty;
    public decimal QtyUsed { get; set; }
}

public class CreateProductionOutputDto
{
    public string PackSku { get; set; } = string.Empty;
    public int UnitsPerPack { get; set; }
    public int PacksProduced { get; set; }
    public decimal Waste { get; set; }
}

public class UpdateProductionDto
{
    public DateTime ProductionDate { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public int UserId { get; set; }
    public int? CustomerBranchId { get; set; }
    public string? Remark { get; set; }
    public List<CreateProductionSourceMaterialDto> SourceMaterials { get; set; } = new();
    public List<CreateProductionOutputDto> Outputs { get; set; } = new();
}
