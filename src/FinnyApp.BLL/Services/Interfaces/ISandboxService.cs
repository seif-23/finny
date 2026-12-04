using FinnyApp.BLL.Models;
using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.Services.Interfaces;

public interface ISandboxService
{
    Task<List<Asset>> GetAssetsAsync();
    Task<Dictionary<int, IReadOnlyList<AssetPriceHistory>>> GetPriceHistoryAsync();
    Task<(decimal Value, decimal ProfitLoss)> GetPortfolioSummaryAsync(int childId);
    Task<ServiceResult> BuyAsync(int childId, int assetId, decimal quantity);
    Task<ServiceResult> SellAsync(int childId, int assetId, decimal quantity);
    Task<List<Holding>> GetHoldingsAsync(int childId);
}
