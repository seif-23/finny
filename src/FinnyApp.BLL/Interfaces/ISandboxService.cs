using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces;

public interface ISandboxService
{
    Task<List<Asset>> GetAssetsAsync();
    Task<List<Holding>> GetHoldingsAsync(int childId);
    Task<ServiceResult<bool>> BuyAsync(int childId, int assetId, decimal quantity);
    Task<ServiceResult<bool>> SellAsync(int childId, int assetId, decimal quantity);
}
