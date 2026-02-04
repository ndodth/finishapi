namespace PCF.API.Modules.ProductionBatch.Dtos;

public class ProductionBatchDto
{
    public string Id { get; set; } = null!;
    public string ProductionOrderId { get; set; } = null!;
    public DateTime ProductionDate { get; set; }
    public decimal ProducedQuantity { get; set; }
    public decimal GoodQuantity { get; set; }
    public decimal RejectQuantity { get; set; }
    public decimal FailQuantity { get; set; }
    public string? ProducedBy { get; set; }
    public string? Supervisor { get; set; }
    public string Status { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public class CreateProductionBatchDto
{
    public string ProductionOrderId { get; set; } = null!;
    public DateTime ProductionDate { get; set; }
    public decimal ProducedQuantity { get; set; }
    public decimal GoodQuantity { get; set; }
    public decimal RejectQuantity { get; set; } = 0;
    public decimal FailQuantity { get; set; } = 0;
    public string? ProducedBy { get; set; }
    public string? Supervisor { get; set; }
    public string? Notes { get; set; }
}

public class UpdateProductionBatchQCDto
{
    public decimal GoodQuantity { get; set; }
    public decimal RejectQuantity { get; set; }
    public decimal FailQuantity { get; set; }
    public string? QCBy { get; set; }
    public string? Notes { get; set; }
}
