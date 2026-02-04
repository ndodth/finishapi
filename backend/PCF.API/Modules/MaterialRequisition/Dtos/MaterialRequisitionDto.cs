using System;
using System.Collections.Generic;

namespace PCF.API.Modules.MaterialRequisition.Dtos;

public class MaterialRequisitionDto
{
    public string Id { get; set; } = null!;
    public string ProductionOrderId { get; set; } = null!;
    public DateTime RequisitionDate { get; set; }
    public decimal Quantity { get; set; }
    public string UomId { get; set; } = null!;
    public string? RequestedBy { get; set; }
    public string? WarehouseId { get; set; }
    public string Status { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public List<MaterialRequisitionLineDto> Lines { get; set; } = new();
}

public class MaterialRequisitionLineDto
{
    public string Id { get; set; } = null!;
    public string RequisitionId { get; set; } = null!;
    public string ProductSkuId { get; set; } = null!;
    public string UomId { get; set; } = null!;
    public decimal Quantity { get; set; }
    public string? RequisitionBy { get; set; }
    public string? StockLotId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
}

public class CreateMaterialRequisitionDto
{
    public string ProductionOrderId { get; set; } = null!;
    public DateTime RequisitionDate { get; set; }
    public string? RequestedBy { get; set; }
    public string? Notes { get; set; }
    public List<CreateMaterialRequisitionLineDto> Lines { get; set; } = new();
}

public class CreateMaterialRequisitionLineDto
{
    public string ProductSkuId { get; set; } = null!;
    public string UomId { get; set; } = null!;
    public decimal Quantity { get; set; }
    public string? StockLotId { get; set; }
}
