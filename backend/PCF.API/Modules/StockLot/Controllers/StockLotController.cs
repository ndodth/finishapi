using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.StockLot.Dtos;
using PCF.API.Modules.StockLot.Services;

namespace PCF.API.Modules.StockLot.Controllers;

[ApiController]
[Route("api/stocklot")]
public class StockLotController : ControllerBase
{
    private readonly IStockLotService _stockLotService;

    public StockLotController(IStockLotService stockLotService)
    {
        _stockLotService = stockLotService;
    }

    /// <summary>
    /// Upsert Stock Lot by (product_sku_id, warehouse_id, received_date)
    /// - not found => create
    /// - found     => update
    /// </summary>
    [HttpPost("upsert")]
    public async Task<IActionResult> Upsert([FromBody] StockLotUpsertRequest request)
    {
        try
        {
            var result = await _stockLotService.UpsertAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// สรุปการ "รับสินค้า" ของ PO ในวัน receivedDate โดยอิง stock_lots.received_date
    /// - ดึง PO ของวันนั้น (po.order_date อยู่ในวันเดียวกัน)
    /// - รวมยอดที่รับในวันนั้น (receivedQtyOnDate)
    /// - รวมยอดรับสะสมทั้งหมด (receivedQtyTotal)
    /// </summary>
    /// <param name="receivedDate">วันที่รับสินค้า (YYYY-MM-DD)</param>
    /// <param name="warehouseId">กรองตามคลัง (optional)</param>
    [HttpGet("po-receipt-summary")]
    public async Task<IActionResult> GetPoReceiptSummary(
    [FromQuery] DateTime? fromDate,
    [FromQuery] DateTime? toDate,
    [FromQuery] string? productSkuId = null,
    [FromQuery] string? warehouseId = null)
    {
        var rows = await _stockLotService.GetPoReceiptSummaryAsync(fromDate, toDate, productSkuId, warehouseId);
        return Ok(new { success = true, data = rows });
    }

    /// <summary>
    /// Get stock quantity for a specific product SKU that belongs to a specific sales order
    /// </summary>
    /// <param name="salesOrderId">Sales Order ID</param>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <returns>Available stock quantity for the sales order</returns>
    [HttpGet("by-sales-order/{salesOrderId}/{productSkuId}")]
    public async Task<IActionResult> GetStockBySalesOrder(string salesOrderId, string productSkuId)
    {
        try
        {
            var stockQuantity = await _stockLotService.GetStockBySalesOrderAsync(salesOrderId, productSkuId);
            return Ok(new { success = true, data = stockQuantity });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Get delivered quantity for a specific product SKU in a sales order
    /// </summary>
    /// <param name="salesOrderId">Sales Order ID</param>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <returns>Total delivered quantity for the product in this sales order</returns>
    [HttpGet("delivered-by-sales-order/{salesOrderId}/{productSkuId}")]
    public async Task<IActionResult> GetDeliveredBySalesOrder(string salesOrderId, string productSkuId)
    {
        try
        {
            var deliveredQuantity = await _stockLotService.GetDeliveredBySalesOrderAsync(salesOrderId, productSkuId);
            return Ok(new { success = true, data = deliveredQuantity });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Get all stock lots
    /// </summary>
    /// <returns>List of stock lots</returns>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var stockLots = await _stockLotService.GetAllAsync();
        return Ok(new { success = true, data = stockLots });
    }

    /// <summary>
    /// Get stock lot by id
    /// </summary>
    /// <param name="id">Stock lot ID</param>
    /// <returns>Stock lot details</returns>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var stockLot = await _stockLotService.GetByIdAsync(id);
        if (stockLot == null)
            return NotFound(new { success = false, message = "Stock lot not found" });

        return Ok(new { success = true, data = stockLot });
    }

    /// <summary>
    /// Get stock lots by product SKU
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <returns>List of stock lots for the product</returns>
    [HttpGet("by-product/{productSkuId}")]
    public async Task<IActionResult> GetByProductSku(string productSkuId)
    {
        var stockLots = await _stockLotService.GetByProductSkuAsync(productSkuId);
        return Ok(new { success = true, data = stockLots });
    }

    /// <summary>
    /// Get stock lots by warehouse
    /// </summary>
    /// <param name="warehouseId">Warehouse ID</param>
    /// <returns>List of stock lots in the warehouse</returns>
    [HttpGet("by-warehouse/{warehouseId}")]
    public async Task<IActionResult> GetByWarehouse(string warehouseId)
    {
        var stockLots = await _stockLotService.GetByWarehouseAsync(warehouseId);
        return Ok(new { success = true, data = stockLots });
    }

    /// <summary>
    /// Create a new stock lot
    /// </summary>
    /// <param name="request">Stock lot creation request</param>
    /// <returns>Created stock lot</returns>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStockLotRequest request)
    {
        try
        {
            var stockLot = await _stockLotService.CreateAsync(request);
            return Ok(new { success = true, data = stockLot });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Update an existing stock lot
    /// </summary>
    /// <param name="id">Stock lot ID</param>
    /// <param name="request">Stock lot update request</param>
    /// <returns>Updated stock lot</returns>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateStockLotRequest request)
    {
        try
        {
            var stockLot = await _stockLotService.UpdateAsync(id, request);
            if (stockLot == null)
                return NotFound(new { success = false, message = "Stock lot not found" });

            return Ok(new { success = true, data = stockLot });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Delete a stock lot
    /// </summary>
    /// <param name="id">Stock lot ID</param>
    /// <returns>Success result</returns>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try
        {
            var result = await _stockLotService.DeleteAsync(id);
            if (!result)
                return NotFound(new { success = false, message = "Stock lot not found" });

            return Ok(new { success = true, message = "Stock lot deleted successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Get available stock for a product SKU
    /// </summary>
    /// <param name="productSkuId">Product SKU ID</param>
    /// <param name="warehouseId">Warehouse ID (optional)</param>
    /// <returns>Available stock quantity</returns>
    [HttpGet("available-stock/{productSkuId}")]
    public async Task<IActionResult> GetAvailableStock(string productSkuId, [FromQuery] string? warehouseId = null)
    {
        var availableStock = await _stockLotService.GetAvailableStockAsync(productSkuId, warehouseId);
        return Ok(new { success = true, data = availableStock });
    }

    /// <summary>
    /// Get expiring stock lots
    /// </summary>
    /// <param name="days">Number of days to check for expiry</param>
    /// <returns>List of expiring stock lots</returns>
    [HttpGet("expiring")]
    public async Task<IActionResult> GetExpiringStock([FromQuery] int days = 30)
    {
        var expiringStock = await _stockLotService.GetExpiringStockAsync(days);
        return Ok(new { success = true, data = expiringStock });
    }
}