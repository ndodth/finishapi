
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCF.API.Data;
using PCF.API.Modules.PurchaseOrders.Models;

var date = new DateOnly(2026, 1, 19);
var startUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
var endUtc = startUtc.AddDays(1);
var thaiOffsetUtc = startUtc.AddHours(-7);

Console.WriteLine($"Range: {thaiOffsetUtc} to {endUtc}");

var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseNpgsql("Host=localhost;Database=pcf_dev;Username=postgres;Password=postgres")
    .Options;

using var db = new ApplicationDbContext(options);

var pos = await db.PurchaseOrders
    .Include(p => p.PurchaseOrderLines)
    .Where(p => p.OrderDate >= thaiOffsetUtc && p.OrderDate < endUtc)
    .ToListAsync();

Console.WriteLine($"Found {pos.Count} POs");
foreach (var po in pos)
{
    Console.WriteLine($"PO: {po.Id} Status: {po.Status} Date: {po.OrderDate}");
    foreach (var line in po.PurchaseOrderLines)
    {
        Console.WriteLine($"  - SKU: {line.ProductSkuId} Qty: {line.Quantity} UOM: {line.UomId}");
    }
}
