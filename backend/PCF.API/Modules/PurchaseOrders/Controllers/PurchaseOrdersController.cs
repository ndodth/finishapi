using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.PurchaseOrders.Dtos;
using PCF.API.Modules.PurchaseOrders.Services;
using PCF.API.Modules.SalesOrder.Dtos;
using PCF.API.Modules.SalesOrder.Services;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace PCF.API.Modules.PurchaseOrders.Controllers;

[ApiController]
[Route("api/purchase-orders")]
public class PurchaseOrdersController : ControllerBase
{
    private readonly IPurchaseOrdersService _service;

    public PurchaseOrdersController(IPurchaseOrdersService service)
    {
        _service = service;
    }
    
    [HttpGet("suggestions/confirmed")]
    public async Task<IActionResult> GetConfirmedSuggestions([FromQuery] DateOnly date, [FromQuery] string status = "CONFIRMED")
    {
        var result = await _service.GetPurchaseOrderByDateAsync(date, status);
        return Ok(result);
    }

    /// <summary>
    /// GET api/purchase-orders/by-date?date=2025-12-01
    /// ลำดับการหา:
    /// 1) purchase_orders + purchase_order_lines
    /// 2) ถ้าไม่พบ -> sales_orders + sales_order_lines
    /// 3) ถ้าไม่พบ -> ส่ง list ว่าง
    /// </summary>
    [HttpGet("by-date")]
    public async Task<IActionResult> GetByDate([FromQuery] DateOnly date)
    {
        var result = await _service.GetByDateAsync(date);
        return Ok(result);
    }

    /// <summary>
    /// Confirm Sales Orders ตาม id และสร้าง Purchase Orders ถ้ายังไม่มีของวันนั้น
    /// POST api/SalesOrder/confirm-to-purchase
    /// </summary>
    [HttpPost("confirm-to-purchase")]
    public async Task<ActionResult<ConfirmSalesToPurchaseResponseDto>> ConfirmToPurchase(
        [FromBody] ConfirmSalesToPurchaseRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _service.ConfirmSalesToPurchaseAsync(request, userId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            //_logger.LogError(ex, "Error confirm sales orders and create purchase orders");
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// ✅ ดึง Purchase Order Suggestions พร้อมคำนวณ stock (ของที่ต้องสั่งซื้อ)
    /// GET api/purchase-orders/suggestions?date=2025-12-01
    /// </summary>
    [HttpGet("suggestions")]
    public async Task<IActionResult> GetSuggestions([FromQuery] DateOnly date, [FromQuery] string[]? includeRejectForSkus = null)
    {
        Console.WriteLine($"[DEBUG-CTRL] GetSuggestions Date={date} RejectSKUs={(includeRejectForSkus != null ? string.Join(",", includeRejectForSkus) : "none")}");
        try
        {
            var result = await _service.GetPurchaseOrderSuggestionsAsync(date, includeRejectForSkus);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// ✅ ดึงข้อมูลของพร้อมส่ง (stock เพียงพอ)
    /// GET api/purchase-orders/ready-to-ship?date=2025-12-01
    /// </summary>
    [HttpGet("ready-to-ship")]
    public async Task<IActionResult> GetReadyToShip([FromQuery] DateOnly date)
    {
        try
        {
            var result = await _service.GetReadyToShipAsync(date);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// ✅ ดึงข้อมูล PO สำหรับหน้ารับสินค้า (query จาก purchase_orders ไม่สร้าง GR ล่วงหน้า)
    /// GET api/purchase-orders/receive-view?date=2025-12-01
    /// </summary>
    [HttpGet("receive-view")]
    public async Task<IActionResult> GetReceiveView([FromQuery] DateOnly date, [FromQuery] string? status = null)
    {
        try
        {
            var result = await _service.GetReceiveViewByDateAsync(date, status);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// ✅ Confirm Purchase Orders และสร้าง Goods Receipts (สำหรับของที่ต้องสั่งซื้อ)
    /// POST api/purchase-orders/confirm
    /// </summary>
    [HttpPost("confirm")]
    public async Task<IActionResult> ConfirmPurchaseOrders([FromBody] ConfirmPurchaseOrdersRequestDto request)
    {
        try
        {
            var json = JsonSerializer.Serialize(
                request,
                new JsonSerializerOptions
                {
                    WriteIndented = true,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                }
            );

            Console.WriteLine("========== [POST] /api/purchase-orders/confirm (payload) ==========");
            Console.WriteLine(json);
            Console.WriteLine("========== [END PAYLOAD] ==========================================");


            // ✅ validate ขั้นต้น
            if (request?.PurchaseOrders == null || request.PurchaseOrders.Count == 0)
                return BadRequest(new { message = "PurchaseOrders is required." });

            foreach (var po in request.PurchaseOrders)
            {
                if (po == null) continue;

                var hasPoId = !string.IsNullOrWhiteSpace(po.PurchaseOrderId);

                // ถ้าไม่มี PO id => ต้องมี SupplierId เพื่อ insert ใหม่
                if (!hasPoId && string.IsNullOrWhiteSpace(po.SupplierId))
                    return BadRequest(new { message = "SupplierId is required when PurchaseOrderId is not provided." });

                if (po.Lines == null || po.Lines.Count == 0)
                    return BadRequest(new { message = "Lines is required (at least 1 line)." });
            }

            var userId = request.UserId;
            var result = await _service.ConfirmPurchaseOrdersAsync(request, userId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// ✅ Confirm Ready to Ship และสร้าง Delivery Orders (สำหรับของพร้อมส่ง)
    /// POST api/purchase-orders/confirm-delivery
    /// </summary>
    [HttpPost("confirm-delivery")]
    public async Task<IActionResult> ConfirmReadyToShip([FromBody] ConfirmReadyToShipRequestDto request)
    {
        try
        {
            var userId = request.UserId ?? "USR-2025110016"; // Fallback to default user
            var result = await _service.ConfirmReadyToShipAsync(request, userId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    private string? GetCurrentUserId()
    {
        var uid = User.Identity?.Name;
        // If empty or null, return null so DB constraint is not violated (UpdatedBy allow null)
        return string.IsNullOrWhiteSpace(uid) ? null : uid;
    }

    [HttpGet("by-date/export")]
    public async Task<IActionResult> ExportByDate([FromQuery] DateOnly date)
    {
        try
        {
            var zipBytes = await _service.ExportSupplierPurchaseOrdersZipByDateAsync(date);
            var fileName = $"PO_Suppliers_{date:yyyy-MM-dd}.zip";
            return File(zipBytes, "application/zip", fileName);
        }
        catch (Exception ex)
        {
            // ถ้ามี ILogger<PurchasesOrdersController> ให้ Log ด้วยจะดีมาก
            return StatusCode(500, new { message = ex.Message, detail = ex.ToString() });
        }
    }

    [HttpGet("by-date/export/pdfs")]
    public async Task<IActionResult> ExportPdfListByDate([FromQuery] DateOnly date)
    {
        try
        {
            var items = await _service.GetSupplierPurchaseOrderPdfListByDateAsync(date);
            return Ok(new
            {
                date = date.ToString("yyyy-MM-dd"),
                items
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("by-date/export/pdf")]
    public async Task<IActionResult> ExportPdfByDateSupplier([FromQuery] DateOnly date, [FromQuery] string supplierId)
    {
        try
        {
            var (bytes, fileName) = await _service.ExportSupplierPurchaseOrderPdfByDateAsync(date, supplierId);
            return File(bytes, "application/pdf", fileName);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ✅ NEW: Export PDF for CONFIRMED POs (same logic, different route for frontend clarity)
    [HttpGet("confirmed/by-date/export/pdf")]
    public async Task<IActionResult> ExportConfirmedPdfByDateSupplier([FromQuery] DateOnly date, [FromQuery] string supplierId, [FromQuery] string? userId = null)
    {
        try
        {
            var targetUserId = !string.IsNullOrWhiteSpace(userId) ? userId : GetCurrentUserId();
            var (bytes, fileName) = await _service.ExportConfirmedSupplierPurchaseOrderPdfByDateAsync(date, supplierId, targetUserId);
            return File(bytes, "application/pdf", fileName);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ✅ NEW: Export PDF for a SINGLE Purchase Order by ID (not combined by supplier)
    [HttpGet("{id}/export/pdf")]
    public async Task<IActionResult> ExportPdfByPoId(string id, [FromQuery] string? userId = null)
    {
        try
        {
            var targetUserId = !string.IsNullOrWhiteSpace(userId) ? userId : GetCurrentUserId();
            var (bytes, fileName) = await _service.ExportPurchaseOrderPdfByIdAsync(id, targetUserId);
            return File(bytes, "application/pdf", fileName);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================
    // CRUD Operations
    // ============================================

    /// <summary>
    /// GET api/purchase-orders/list
    /// </summary>
    [HttpGet("list")]
    public async Task<IActionResult> GetList(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 20,
        [FromQuery] string? keyword = null,
        [FromQuery] string? status = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] string? supplierId = null,
        [FromQuery] string? warehouseId = null)
    {
        var result = await _service.GetListAsync(page, limit, keyword, status, fromDate, toDate, supplierId, warehouseId);
        return Ok(result);
    }

    /// <summary>
    /// GET api/purchase-orders/{id}
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var result = await _service.GetByIdAsync(id);
        if (result == null)
            return NotFound(new { message = $"Purchase Order {id} not found" });
        return Ok(result);
    }

    /// <summary>
    /// POST api/purchase-orders
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseOrderDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _service.CreateAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// PUT api/purchase-orders/{id}
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdatePurchaseOrderDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _service.UpdateAsync(id, dto, userId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// DELETE api/purchase-orders/{id}
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// ยกเลิก PO ที่ Confirm แล้ว
    /// PATCH api/purchase-orders/{id}/cancel
    /// </summary>
    [HttpPatch("{id}/cancel")]
    public async Task<IActionResult> Cancel(string id, [FromQuery] string? userId = null)
    {
        try
        {
            var targetUserId = !string.IsNullOrWhiteSpace(userId) ? userId : GetCurrentUserId();
            await _service.CancelAsync(id, targetUserId);
            return Ok(new { message = $"PO {id} ถูกยกเลิกแล้ว" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    /// <summary>
    /// ปิด PO (Supplier ส่งของไม่ครบ และไม่ส่งอีกแล้ว)
    /// PATCH api/purchase-orders/{id}/close
    /// </summary>
    [HttpPatch("{id}/close")]
    public async Task<IActionResult> ClosePO(string id, [FromQuery] string? userId = null)
    {
        try
        {
            var targetUserId = !string.IsNullOrWhiteSpace(userId) ? userId : GetCurrentUserId();
            await _service.ClosePurchaseOrderAsync(id, targetUserId);
            return Ok(new { message = $"PO {id} ถูกปิดแล้ว (ไม่รอรับของอีก)" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

}
