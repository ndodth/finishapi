using System.ComponentModel.DataAnnotations;
using PCF.API.Models;
using System;
using System.Collections.Generic;

namespace PCF.API.Modules.SalesOrder.Dtos
{
    public class SalesOrderListQuery
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Status { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        /// <summary>ถ้า true จะ include Lines</summary>
        public bool IncludeLines { get; set; } = false;
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int Total { get; set; }
    }

    // -------------------- DTOs --------------------
    public class SalesOrderListItemDto
    {
        public string Id { get; set; } = null!;

        public string CustomerId { get; set; } = null!;
        public string? CustomerCode { get; set; }
        public MultiLangString CustomerName { get; set; } = new();

        public string? WarehouseId { get; set; }
        public string? WarehouseCode { get; set; }
        public MultiLangString? WarehouseName { get; set; }

        public DateTime OrderDate { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public string Status { get; set; } = null!;
        public string? PaymentTerms { get; set; }
        public string? Notes { get; set; }
        public decimal? TotalAmount { get; set; }

        /// <summary>ถ้า true = มี PurchaseOrder สร้างจาก SO นี้แล้ว (ไม่ควร Edit)</summary>
        public bool HasPurchaseOrder { get; set; }

        public List<SalesOrderLineDto>? Lines { get; set; } // ใส่เมื่อ includeLines=true
    }

    public class SalesOrderDetailDto
    {
        public string Id { get; set; } = null!;

        public string CustomerId { get; set; } = null!;
        public string? CustomerCode { get; set; }
        public MultiLangString CustomerName { get; set; } = new();

        public string? WarehouseId { get; set; }
        public string? WarehouseCode { get; set; }
        public MultiLangString? WarehouseName { get; set; }

        public DateTime OrderDate { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public string Status { get; set; } = null!;
        public string? PaymentTerms { get; set; }
        public string? Notes { get; set; }
        public decimal? TotalAmount { get; set; }

        /// <summary>ถ้า true = มี PurchaseOrder สร้างจาก SO นี้แล้ว</summary>
        public bool HasPurchaseOrder { get; set; }

        public List<SalesOrderLineDto> Lines { get; set; } = new();
    }

    public class SalesOrderLineDto
    {
        public string Id { get; set; } = null!;
        public string OrderId { get; set; } = null!;

        public string ProductSkuId { get; set; } = null!;
        public string? ProductSkuCode { get; set; }
        public MultiLangString? ProductName { get; set; }

        public string UomId { get; set; } = null!;
        public string? UomCode { get; set; }
        public MultiLangString? UomName { get; set; }

        public string? CustomerBranchId { get; set; }
        public string? CustomerBranchCode { get; set; }
        public MultiLangString? CustomerBranchName { get; set; }

        public string? WarehouseId { get; set; }
        public string? WarehouseCode { get; set; }
        public MultiLangString? WarehouseName { get; set; }

        public string? RegionId { get; set; }
        public MultiLangString? RegionName { get; set; }

        public decimal Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? DiscountPercent { get; set; }
        public decimal? DiscountAmount { get; set; }
        public decimal? LineTotal { get; set; }

        public string? Notes { get; set; }
        public string? DocNo { get; set; }

        public decimal? CommissionPercent { get; set; }
        public decimal? CommissionAmount { get; set; }
        public decimal? Payback { get; set; }
    }
    public class SalesOrderCreateRequest
    {
        [Required]
        public string CustomerId { get; set; } = null!;

        public string? WarehouseId { get; set; }

        /// <summary>ถ้าไม่ส่งมา จะใช้เวลาปัจจุบัน (UTC)</summary>
        public DateTime? OrderDate { get; set; }

        public DateTime? DeliveryDate { get; set; }

        /// <summary>DRAFT, CONFIRMED, IN_PROGRESS, COMPLETED, CANCELLED (default = DRAFT)</summary>
        public string? Status { get; set; }

        public string? PaymentTerms { get; set; }
        public string? Notes { get; set; }

        /// <summary>ถ้าไม่ส่งมา จะคำนวณจาก Lines</summary>
        public decimal? TotalAmount { get; set; }

        [Required]
        [MinLength(1)]
        public List<SalesOrderLineCreateRequest> Lines { get; set; } = new();
    }

    public class SalesOrderLineCreateRequest
    {
        [Required]
        public string ProductSkuId { get; set; } = null!;

        /// <summary>สาขาของลูกค้า</summary>
        public string? CustomerBranchId { get; set; }

        [Required]
        public decimal Quantity { get; set; }

        [Required]
        public string UomId { get; set; } = null!;

        public decimal? UnitPrice { get; set; }
        public decimal? DiscountPercent { get; set; }
        public decimal? DiscountAmount { get; set; }
        public decimal? LineTotal { get; set; }
        public string? Notes { get; set; }

        public string? DocNo { get; set; }
        public string? WarehouseId { get; set; }
        public string? RegionId { get; set; }

        public decimal? CommissionPercent { get; set; }
        public decimal? CommissionAmount { get; set; }
        public decimal? Payback { get; set; }
    }

    public class SalesOrderCreateResponse
    {
        public string Id { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTime OrderDate { get; set; }
        public int LineCount { get; set; }
    }
    public class SalesOrderUpdateRequest
    {
        // อนุญาตให้แก้ได้
        [Required]
        public string CustomerId { get; set; } = null!;

        public string? WarehouseId { get; set; }

        public DateTime? OrderDate { get; set; }
        public DateTime? DeliveryDate { get; set; }

        public string? PaymentTerms { get; set; }
        public string? Notes { get; set; }

        // ส่ง lines ใหม่ทั้งชุด (Replace)
        [Required]
        [MinLength(1)]
        public List<SalesOrderLineUpsertRequest> Lines { get; set; } = new();
    }

    public class SalesOrderLineUpsertRequest
    {
        [Required]
        public string ProductSkuId { get; set; } = null!;

        [Required]
        public decimal Quantity { get; set; }

        [Required]
        public string UomId { get; set; } = null!;

        public decimal? UnitPrice { get; set; }
        public decimal? DiscountPercent { get; set; }
        public decimal? DiscountAmount { get; set; }
        public decimal? LineTotal { get; set; }

        public string? Notes { get; set; }
        public string? DocNo { get; set; }

        public string? WarehouseId { get; set; }
        public string? RegionId { get; set; }

        public decimal? CommissionPercent { get; set; }
        public decimal? CommissionAmount { get; set; }
        public decimal? Payback { get; set; }
    }

    public class SalesOrderUpdateResponse
    {
        public string Id { get; set; } = null!;
        public string Status { get; set; } = null!;
        public decimal? TotalAmount { get; set; }
        public int LineCount { get; set; }
    }

}
