using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using PCF.API.Modules.SalesOrder.Dtos;
using PCF.API.Modules.SalesOrder.Services;

namespace PCF.API.Modules.SalesOrder.Controllers;

[ApiController]
[Route("api/SalesOrder")]
public class SalesOrderController : ControllerBase
{
    private readonly ISalesOrderService _salesOrderService;
    private readonly ILogger<SalesOrderController> _logger;

    public SalesOrderController(
        ISalesOrderService salesOrderService,
        ILogger<SalesOrderController> logger)
    {
        _salesOrderService = salesOrderService;
        _logger = logger;
    }

    private string GetCurrentUserId()
    {
        // ถ้ายังไม่มีระบบ auth: ให้ใช้ "system" ไปก่อนเหมือน PurchaseOrders
        return "system";
    }

    /// <summary>
    /// GET /api/SalesOrder?fromDate=2025-12-11&toDate=2025-12-12&status=CONFIRMED&page=1&pageSize=20&includeLines=true
    /// ส่งกลับแบบแนบ id + (code/name) สำหรับ field ที่ ref ได้ เช่น customer, warehouse, sku, uom
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<SalesOrderListItemDto>>> GetList(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeLines = false)
    {
        var q = new SalesOrderListQuery
        {
            FromDate = fromDate,
            ToDate = toDate,
            Status = status,
            Page = page,
            PageSize = pageSize,
            IncludeLines = includeLines
        };

        var res = await _salesOrderService.GetSalesOrdersAsync(q);
        return Ok(res);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SalesOrderDetailDto>> GetById(
        [FromRoute] string id,
        [FromQuery] bool includeLines = true)
    {
        var res = await _salesOrderService.GetSalesOrderByIdAsync(id, includeLines);
        if (res == null) return NotFound(new { message = $"SalesOrder not found: {id}" });
        return Ok(res);
    }

    [HttpGet("latest-by-customer/{customerId}")]
    public async Task<ActionResult<SalesOrderDetailDto>> GetLatestByCustomer([FromRoute] string customerId)
    {
        var res = await _salesOrderService.GetLatestByCustomerAsync(customerId);
        if (res == null) return NotFound(new { message = "No previous confirmed orders found for this customer" });
        return Ok(res);
    }

    [HttpGet("{id}/lines")]
    public async Task<ActionResult> GetLines([FromRoute] string id)
    {
        var res = await _salesOrderService.GetSalesOrderByIdAsync(id, true);
        if (res == null) return NotFound(new { message = $"SalesOrder not found: {id}" });
        return Ok(new { lines = res.Lines ?? new List<SalesOrderLineDto>() });
    }

    /// <summary>
    /// Create SalesOrder + SalesOrderLines (ไม่ต้องส่ง id เพราะ DB สร้างอัตโนมัติ)
    /// POST /api/SalesOrder
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SalesOrderCreateResponse>> Create([FromBody] SalesOrderCreateRequest req)
    {
        try
        {
            var result = await _salesOrderService.CreateAsync(req, GetCurrentUserId());
            return CreatedAtAction(nameof(Create), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid create sales order request");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Create sales order failed");
            return StatusCode(500, new { message = "Create sales order failed", detail = ex.Message });
        }
    }

    /// <summary>
    /// Update SalesOrder (DRAFT เท่านั้น)
    /// PUT /api/SalesOrder/{id}
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<SalesOrderUpdateResponse>> UpdateDraft([FromRoute] string id, [FromBody] SalesOrderUpdateRequest req)
    {
        try
        {
            var result = await _salesOrderService.UpdateDraftAsync(id, req, GetCurrentUserId());
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message, salesOrderId = id });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message, salesOrderId = id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Update sales order failed");
            return StatusCode(500, new { message = "Update sales order failed", detail = ex.Message });
        }
    }

    /// <summary>
    /// Confirm SalesOrder (เปลี่ยน status -> CONFIRMED)
    /// POST /api/SalesOrder/{id}/confirm?allowMissingSuppliers=true
    /// </summary>
    [HttpPost("{id}/confirm")]
    public async Task<ActionResult<SalesOrderConfirmResponse>> Confirm([FromRoute] string id, [FromQuery] bool allowMissingSuppliers = true)
    {
        try
        {
            var result = await _salesOrderService.ConfirmAsync(id, GetCurrentUserId(), allowMissingSuppliers);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message, salesOrderId = id });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message, salesOrderId = id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Confirm sales order failed");
            return StatusCode(500, new { message = "Confirm sales order failed", detail = ex.Message });
        }
    }

    /// <summary>
    /// Delete SalesOrder (ถ้ายัง DRAFT)
    /// DELETE /api/SalesOrder/{id}
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] string id)
    {
        try
        {
            await _salesOrderService.DeleteAsync(id);
            return NoContent(); // 204
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message, salesOrderId = id });
        }
    }

    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel([FromRoute] string id)
    {
        try
        {
            await _salesOrderService.CancelAsync(id, GetCurrentUserId());
            return Ok(new { message = "Cancelled success" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cancel sales order failed");
            return StatusCode(500, new { message = "Cancel failed", detail = ex.Message });
        }
    }

    /// <summary>
    /// Upload Excel แล้ว Preview การแกะข้อมูล (ยังไม่เขียนลง DB)
    /// POST /api/SalesOrder/import-excel/preview (multipart/form-data)
    /// form-data:
    /// - file: .xlsx
    /// - customerId: CUS-00001
    /// </summary>
    [HttpPost("import-excel/preview")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportExcelPreview(
    [FromForm] IFormFile file,
    [FromForm] string customerId,
    [FromForm] bool createOrder = false)
    {
        if (file == null || file.Length == 0) return BadRequest(new { message = "กรุณาแนบไฟล์" });
        if (string.IsNullOrWhiteSpace(customerId)) return BadRequest(new { message = "กรุณาระบุ customerId" });

        try
        {
            var res = await _salesOrderService.ImportExcelPreviewAsync(file, customerId.Trim(), createOrder);
            return Ok(res);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import Excel preview failed");
            return StatusCode(500, new { message = "Import Excel failed", detail = ex.Message });
        }
    }


    [HttpGet("export-customer-order")]
    public async Task<IActionResult> ExportCustomerOrder([FromQuery] DateOnly date)
    {
        var fileBytes = await _salesOrderService.ExportCustomerOrderXlsxAsync(date);

        var fileName = $"customer-order-{date:yyyyMMdd}.xlsx";
        return File(fileBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }
}
