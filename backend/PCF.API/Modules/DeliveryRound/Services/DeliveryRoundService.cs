using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.DeliveryRound.Dtos;
using DeliveryRoundEntity = PCF.API.Models.DeliveryRound;

namespace PCF.API.Modules.DeliveryRound.Services;

public class DeliveryRoundService(PCFDbContext context) : IDeliveryRoundService
{
    public async Task<List<DeliveryRoundDto>> GetAllAsync()
    {
        return await context.DeliveryRounds
            .AsNoTracking()
            .OrderBy(r => r.RoundDate)
            .ThenBy(r => r.RoundNo)
            .Select(r => new DeliveryRoundDto
            {
                Id = r.Id,
                RoundDate = r.RoundDate,
                RoundNo = r.RoundNo,
                StartTime = r.StartTime,
                Status = r.Status
            })
            .ToListAsync();
    }

    public async Task<DeliveryRoundDto?> GetByIdAsync(string id)
    {
        return await context.DeliveryRounds
            .Where(r => r.Id == id)
            .Select(r => new DeliveryRoundDto
            {
                Id = r.Id,
                RoundDate = r.RoundDate,
                RoundNo = r.RoundNo,
                StartTime = r.StartTime,
                Status = r.Status
            })
            .FirstOrDefaultAsync();
    }

    public async Task<DeliveryRoundDto> CreateAsync(DeliveryRoundDto dto)
    {
        var entity = new DeliveryRoundEntity
        {
            RoundDate = dto.RoundDate,
            RoundNo = dto.RoundNo,
            StartTime = dto.StartTime,
            Status = dto.Status
        };

        context.DeliveryRounds.Add(entity);
        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<DeliveryRoundDto?> UpdateAsync(string id, DeliveryRoundDto dto)
    {
        var entity = await context.DeliveryRounds.FindAsync(id);
        if (entity == null)
        {
            return null;
        }

        entity.RoundDate = dto.RoundDate;
        entity.RoundNo = dto.RoundNo;
        entity.StartTime = dto.StartTime;
        entity.Status = dto.Status;

        await context.SaveChangesAsync();

        dto.Id = entity.Id;
        return dto;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var entity = await context.DeliveryRounds.FindAsync(id);
        if (entity == null)
        {
            return false;
        }

        context.DeliveryRounds.Remove(entity);
        await context.SaveChangesAsync();
        return true;
    }
}
