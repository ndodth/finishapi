using Microsoft.AspNetCore.Mvc;
using PCF.API.Modules.StockMove.Dtos;
using PCF.API.Modules.StockMove.Services;

namespace PCF.API.Modules.StockMove.Controllers;

[ApiController]
[Route("api/stock-moves")]
public class StockMoveController : ControllerBase
{
    private readonly IStockMoveService _stockMoveService;

    public StockMoveController(IStockMoveService stockMoveService)
    {
        _stockMoveService = stockMoveService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<StockMoveDto>>> GetAll()
    {
        var moves = await _stockMoveService.GetAllAsync();
        return Ok(moves);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<StockMoveDto>> GetById(string id)
    {
        var move = await _stockMoveService.GetByIdAsync(id);
        if (move == null) return NotFound();
        return Ok(move);
    }

    [HttpGet("by-product/{productSkuId}")]
    public async Task<ActionResult<IEnumerable<StockMoveDto>>> GetByProductSkuId(string productSkuId)
    {
        var moves = await _stockMoveService.GetByProductSkuIdAsync(productSkuId);
        return Ok(moves);
    }

    [HttpGet("by-lot/{stockLotId}")]
    public async Task<ActionResult<IEnumerable<StockMoveDto>>> GetByStockLotId(string stockLotId)
    {
        var moves = await _stockMoveService.GetByStockLotIdAsync(stockLotId);
        return Ok(moves);
    }

    [HttpGet("by-reference")]
    public async Task<ActionResult<IEnumerable<StockMoveDto>>> GetByReference(
        [FromQuery] string referenceType,
        [FromQuery] string referenceId)
    {
        var moves = await _stockMoveService.GetByReferenceAsync(referenceType, referenceId);
        return Ok(moves);
    }

    [HttpPost]
    public async Task<ActionResult<StockMoveDto>> Create([FromBody] CreateStockMoveDto dto)
    {
        // TODO: get userId from JWT
        var move = await _stockMoveService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = move.Id }, move);
    }
}
