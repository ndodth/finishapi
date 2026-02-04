using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PCF.API.Modules.GoodsReceipts.Dtos;

namespace PCF.API.Modules.GoodsReceipts.Services;

public interface IGoodsReceiptService
{
    Task<List<GoodsReceiptDto>> GetOrCreateByDateAsync(DateTime date);
    Task<GoodsReceiptDto> UpsertReceiveAsync(GoodsReceiptUpsertReceiveRequest req);
}
