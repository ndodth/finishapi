using System.Text.Json;
using System.Text.Json.Serialization;
using PCF.API.Data;
using PCF.API.Modules.Bom.Dto;
using Microsoft.EntityFrameworkCore;
using PCF.API.Models;

namespace PCF.API.Modules.Bom.Services;

public class BomService(PCFDbContext context) : IBomService
{
    public async Task<GetBomByProductSkuIdDto> GetBomByProductSkuIdAsync(string productSkuId,string status)
    {
        var res = await context.ProductSkus.AsNoTracking()
            .Include(p => p.Boms)
            .ThenInclude(b => b.BomLines)
            .Where(v => v.Id == productSkuId)
            .Select(p => new GetBomByProductSkuIdDto
            {
                Id = p.Id,
                Name = p.Name,
                BomLines = p.Boms.Where(b => b.Status == status).SelectMany(b => b.BomLines).Select(bl => new BomLineDto
                {
                    MinQuantity = bl.MinQuantity,
                    Id = bl.Id,
                    MaterialId = bl.ProductSku.Id,
                    MaterialName = bl.ProductSku.Name,
                    UomId = bl.Uom.Id,
                    UomName = bl.Uom.Name,
                    Quantity = bl.Quantity,
                    Seq = bl.Seq,
                    ScrapFactor = bl.ScrapFactor,
                    Note = bl.Notes
                }).ToList()
            }).FirstOrDefaultAsync();
        if (res == null)
        {
            throw new BadHttpRequestException("Product SKU not found");
        }
        
        res.BomLines = res.BomLines.OrderBy(b => b.Seq).ToList();
        
        return res;
    }
    
    public async Task SaveBomAsync(SaveBomDto dto,string userId)
    {
        var version = "1.0";
        var productSku = await context.ProductSkus
            .Where(v => v.Id == dto.Id)
            .FirstOrDefaultAsync();
        if (productSku == null)
        {
            throw new BadHttpRequestException("Product SKU not found");
        }
        var allBoms = await context.Boms
            .Where(v => v.ProductSkuId == dto.Id)
            .ToListAsync();
        
        // Find the BOM with the highest version number (numeric comparison, not string)
        var latestBom = allBoms
            .OrderByDescending(v => {
                var parts = v.Version.Split('.');
                return int.TryParse(parts[0], out var major) ? major : 0;
            })
            .FirstOrDefault();
        
        version = "1.0";  // Default version if no BOM exists
        if (latestBom != null)
        {
            version = latestBom.Version;
            // set version = version + 1
            var parts = version.Split('.');
            var major = int.Parse(parts[0]);
            version = $"{major + 1}.0";

            // Mark all ACTIVE boms as OBSOLETE
            foreach (var bom in allBoms.Where(b => b.Status == "ACTIVE"))
            {
                bom.Status = "OBSOLETE";
            }
        }
        var newBom = new Models.Bom
        {
            ProductSkuId = dto.Id,
            Status = "ACTIVE",
            Version = version,
            BomType = dto.BomType ?? "PRODUCTION",
            BomLines = dto.BomLines.Select(bl => new BomLine
            {
                MinQuantity = bl.MinQuantity,
                MaterialId = bl.MaterialId,
                Quantity = bl.Quantity,
                UomId = bl.UomId,
                Seq = bl.Seq,
                ScrapFactor = bl.ScrapFactor,
                ConsumptionType = "FIXED",
                Notes = bl.Note,
                CreatedAt = DateTime.UtcNow,
            }).ToList()
        };
        await context.Boms.AddAsync(newBom);
        await context.SaveChangesAsync();
    }
}
