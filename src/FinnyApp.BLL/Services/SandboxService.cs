using FinnyApp.BLL.Models;
using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public class SandboxService : ISandboxService
    {
        private readonly DContext _context;
        private readonly IJarService _jarService;

        public SandboxService(DContext context, IJarService jarService)
        {
            _context = context;
            _jarService = jarService;
        }

        public async Task<List<Asset>> GetAssetsAsync()
        {
            await EnsureAssetsAsync();
            await _context.SaveChangesAsync();
            return await _context.AssetTable.OrderBy(a => a.Symbol).ToListAsync();
        }

        public async Task<Dictionary<int, IReadOnlyList<AssetPriceHistory>>> GetPriceHistoryAsync()
        {
            var assets = await GetAssetsAsync();
            foreach (var asset in assets)
            {
                if (!await _context.AssetPriceHistoryTable.AnyAsync(history => history.AssetID == asset.ID))
                {
                    _context.AssetPriceHistoryTable.Add(new AssetPriceHistory
                    {
                        AssetID = asset.ID,
                        Asset = asset,
                        Price = asset.Price
                    });
                }
            }

            await _context.SaveChangesAsync();
            var history = await _context.AssetPriceHistoryTable
                .Where(item => assets.Select(asset => asset.ID).Contains(item.AssetID))
                .OrderBy(item => item.RecordedAt)
                .ToListAsync();
            return history
                .GroupBy(item => item.AssetID)
                .ToDictionary(group => group.Key, group => (IReadOnlyList<AssetPriceHistory>)group.TakeLast(60).ToList());
        }

        public async Task<(decimal Value, decimal ProfitLoss)> GetPortfolioSummaryAsync(int childId)
        {
            var holdings = await GetHoldingsAsync(childId);
            var value = holdings.Sum(holding => holding.Quantity * holding.Asset.Price);
            var cost = holdings.Sum(holding => holding.Quantity * holding.AverageCost);
            return (value, value - cost);
        }

        private async Task EnsureAssetsAsync()
        {
            if (await _context.AssetTable.AnyAsync())
            {
                return;
            }

            _context.AssetTable.AddRange(
                new Asset { Symbol = "SAFE", Name = "Safe Fund", Price = 10m, RiskLevel = 1m },
                new Asset { Symbol = "GROW", Name = "Growth Fund", Price = 18m, RiskLevel = 3m },
                new Asset { Symbol = "TECH", Name = "Technology Fund", Price = 25m, RiskLevel = 4m },
                new Asset { Symbol = "GREEN", Name = "Green Fund", Price = 15m, RiskLevel = 2m },
                new Asset { Symbol = "VENT", Name = "Venture Fund", Price = 30m, RiskLevel = 5m });
        }

        public async Task<ServiceResult> BuyAsync(int childId, int assetId, decimal quantity)
        {
            if (quantity <= 0)
            {
                return ServiceResult.Fail("Quantity must be greater than zero.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var child = await _context.ChildTable.FirstOrDefaultAsync(c => c.ID == childId);
            var asset = await _context.AssetTable.FirstOrDefaultAsync(a => a.ID == assetId);
            if (child == null || asset == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Child or asset was not found.");
            }

            await _jarService.EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();

            var investJar = await _context.JarTable
                .FirstOrDefaultAsync(j => j.ChildID == childId && j.Type == JarType.Invest);
            var cost = decimal.Round(asset.Price * quantity, 2);
            var costInFinnies = (int)decimal.Ceiling(cost);

            if (investJar == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Invest jar was not found.");
            }

            var debitedRows = await _context.JarTable
                .Where(jar => jar.ID == investJar.ID && jar.Balance >= costInFinnies)
                .ExecuteUpdateAsync(setters => setters.SetProperty(jar => jar.Balance, jar => jar.Balance - costInFinnies));
            if (debitedRows == 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("The Invest jar does not have enough Finnies.");
            }

            var holding = await _context.HoldingTable
                .FirstOrDefaultAsync(h => h.ChildID == childId && h.AssetID == assetId);

            if (holding == null)
            {
                _context.HoldingTable.Add(new Holding
                {
                    Child = child,
                    ChildID = childId,
                    Asset = asset,
                    AssetID = assetId,
                    Quantity = quantity,
                    AverageCost = asset.Price
                });
            }
            else
            {
                var totalQuantity = holding.Quantity + quantity;
                holding.AverageCost = ((holding.AverageCost * holding.Quantity) + (asset.Price * quantity)) / totalQuantity;
                holding.Quantity = totalQuantity;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> SellAsync(int childId, int assetId, decimal quantity)
        {
            if (quantity <= 0)
            {
                return ServiceResult.Fail("Quantity must be greater than zero.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var holding = await _context.HoldingTable
                .Include(h => h.Asset)
                .FirstOrDefaultAsync(h => h.ChildID == childId && h.AssetID == assetId);

            if (holding == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Not enough holdings to sell.");
            }

            var investJar = await _context.JarTable
                .FirstOrDefaultAsync(j => j.ChildID == childId && j.Type == JarType.Invest);
            if (investJar == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Invest jar was not found.");
            }

            var soldRows = await _context.HoldingTable
                .Where(item => item.ID == holding.ID && item.Quantity >= quantity)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Quantity, item => item.Quantity - quantity));
            if (soldRows == 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Not enough holdings to sell.");
            }

            var proceeds = (int)decimal.Floor(holding.Asset.Price * quantity);
            await _context.JarTable
                .Where(jar => jar.ID == investJar.ID)
                .ExecuteUpdateAsync(setters => setters.SetProperty(jar => jar.Balance, jar => jar.Balance + proceeds));
            await _context.HoldingTable
                .Where(item => item.ID == holding.ID && item.Quantity == 0)
                .ExecuteDeleteAsync();

            await transaction.CommitAsync();
            return ServiceResult.Success();
        }

        public async Task<List<Holding>> GetHoldingsAsync(int childId)
        {
            return await _context.HoldingTable
                .AsNoTracking()
                .Include(h => h.Asset)
                .Where(h => h.ChildID == childId)
                .OrderBy(h => h.Asset.Symbol)
                .ToListAsync();
        }
    }
}
