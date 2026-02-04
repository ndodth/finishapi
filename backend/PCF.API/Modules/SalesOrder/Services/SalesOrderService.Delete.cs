using Microsoft.EntityFrameworkCore;

namespace PCF.API.Modules.SalesOrder.Services;

public partial class SalesOrderService
{
    public async Task DeleteAsync(string salesOrderId)
    {
        if (string.IsNullOrWhiteSpace(salesOrderId))
            throw new InvalidOperationException("salesOrderId is required.");

        var so = await _context.SalesOrders
            .FirstOrDefaultAsync(x => x.Id == salesOrderId);

        if (so == null)
            throw new InvalidOperationException($"SalesOrder not found: {salesOrderId}");

        var status = (so.Status ?? "").Trim().ToUpperInvariant();
        if (status != "DRAFT" && status != "CANCELLED")
            throw new InvalidOperationException(
                $"SalesOrder can be deleted only when status is DRAFT or CANCELLED. current={so.Status}");

        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            // ✅ ตาม Model ของคุณ: FK คือ SalesOrderLine.OrderId (order_id) :contentReference[oaicite:1]{index=1}
            var lines = await _context.SalesOrderLines
                .Where(l => l.OrderId == salesOrderId)
                .ToListAsync();

            if (lines.Count > 0)
                _context.SalesOrderLines.RemoveRange(lines);

            await _context.SaveChangesAsync();

            _context.SalesOrders.Remove(so);
            await _context.SaveChangesAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
