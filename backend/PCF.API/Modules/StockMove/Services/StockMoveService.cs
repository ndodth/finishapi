using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.StockMove.Dtos;

namespace PCF.API.Modules.StockMove.Services;

public class StockMoveService : IStockMoveService
{
    private readonly PCFDbContext _context;
    
    // MoveType IDs - ควรจะมีใน database แล้ว
    private const string MOVE_TYPE_DELIVERY_OUT = "DELIVERY_OUT";

    public StockMoveService(PCFDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<StockMoveDto>> GetAllAsync()
    {
        var moves = await _context.StockMoves
            .Include(x => x.MoveType)
            .OrderByDescending(x => x.MoveDate)
            .ToListAsync();

        return moves.Select(MapToDto);
    }

    public async Task<StockMoveDto?> GetByIdAsync(string id)
    {
        var move = await _context.StockMoves
            .Include(x => x.MoveType)
            .FirstOrDefaultAsync(x => x.Id == id);

        return move == null ? null : MapToDto(move);
    }

    public async Task<IEnumerable<StockMoveDto>> GetByProductSkuIdAsync(string productSkuId)
    {
        var moves = await _context.StockMoves
            .Include(x => x.MoveType)
            .Where(x => x.ProductSkuId == productSkuId)
            .OrderByDescending(x => x.MoveDate)
            .ToListAsync();

        return moves.Select(MapToDto);
    }

    public async Task<IEnumerable<StockMoveDto>> GetByStockLotIdAsync(string stockLotId)
    {
        var moves = await _context.StockMoves
            .Include(x => x.MoveType)
            .Where(x => x.StockLotId == stockLotId)
            .OrderByDescending(x => x.MoveDate)
            .ToListAsync();

        return moves.Select(MapToDto);
    }

    public async Task<IEnumerable<StockMoveDto>> GetByReferenceAsync(string referenceType, string referenceId)
    {
        var moves = await _context.StockMoves
            .Include(x => x.MoveType)
            .Where(x => x.ReferenceType == referenceType && x.ReferenceId == referenceId)
            .OrderByDescending(x => x.MoveDate)
            .ToListAsync();

        return moves.Select(MapToDto);
    }

    public async Task<StockMoveDto> CreateAsync(CreateStockMoveDto dto, string? userId = null)
    {
        var now = DateTime.UtcNow;
        var moveId = $"SM-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var move = new Models.StockMove
        {
            Id = moveId,
            MoveTypeId = dto.MoveTypeId,
            ProductSkuId = dto.ProductSkuId,
            StockLotId = dto.StockLotId,
            FromWarehouseId = dto.FromWarehouseId,
            ToWarehouseId = dto.ToWarehouseId,
            Quantity = dto.Quantity,
            UnitCost = dto.UnitCost,
            UomId = dto.UomId,
            MoveDate = dto.MoveDate ?? now,
            ReferenceType = dto.ReferenceType,
            ReferenceId = dto.ReferenceId,
            Notes = dto.Notes,
            CreatedAt = now,
            CreatedBy = userId,
            UpdatedAt = now,
            UpdatedBy = userId
        };

        _context.StockMoves.Add(move);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(moveId))!;
    }

    public async Task<StockMoveDto> CreateDeliveryOutMoveAsync(
        string productSkuId,
        string stockLotId,
        string? fromWarehouseId,
        decimal quantity,
        string uomId,
        string deliveryOrderId,
        string? userId = null)
    {
        // หา MoveType สำหรับ Delivery OUT
        var moveType = await _context.StockMoveTypes
            .FirstOrDefaultAsync(x => x.Code == MOVE_TYPE_DELIVERY_OUT || x.Direction == "OUT");

        if (moveType == null)
        {
            throw new InvalidOperationException("ไม่พบประเภทการเคลื่อนไหวสต็อกสำหรับการส่งสินค้า");
        }

        var dto = new CreateStockMoveDto
        {
            MoveTypeId = moveType.Id,
            ProductSkuId = productSkuId,
            StockLotId = stockLotId,
            FromWarehouseId = fromWarehouseId,
            Quantity = quantity,
            UomId = uomId,
            ReferenceType = "DELIVERY",
            ReferenceId = deliveryOrderId,
            Notes = $"ส่งสินค้าตามใบส่งสินค้า: {deliveryOrderId}"
        };

        return await CreateAsync(dto, userId);
    }

    private static StockMoveDto MapToDto(Models.StockMove move)
    {
        return new StockMoveDto
        {
            Id = move.Id,
            MoveTypeId = move.MoveTypeId,
            MoveTypeCode = move.MoveType?.Code,
            MoveTypeName = move.MoveType?.Name?.En ?? move.MoveType?.Name?.Th,
            ProductSkuId = move.ProductSkuId,
            StockLotId = move.StockLotId,
            FromWarehouseId = move.FromWarehouseId,
            ToWarehouseId = move.ToWarehouseId,
            Quantity = move.Quantity,
            UnitCost = move.UnitCost,
            UomId = move.UomId,
            MoveDate = move.MoveDate,
            ReferenceType = move.ReferenceType,
            ReferenceId = move.ReferenceId,
            Notes = move.Notes,
            CreatedAt = move.CreatedAt,
            CreatedBy = move.CreatedBy
        };
    }
}
