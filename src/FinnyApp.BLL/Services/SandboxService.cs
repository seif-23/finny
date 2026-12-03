using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public class SandboxService
    {
        private readonly DContext _context;

        public SandboxService(DContext context)
        {
            _context = context;
        }

        public async Task<List<Asset>> GetAssetsAsync()
        {
            await EnsureAssetsAsync();
            await _context.SaveChangesAsync();
            return await _context.AssetTable.OrderBy(a => a.Symbol).ToListAsync();
        }

        public async Task EnsureAssetsAsync()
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

            var jarService = new JarService(_context);
            await jarService.EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();

            var investJar = await _context.JarTable
                .FirstOrDefaultAsync(j => j.ChildID == childId && j.Type == JarType.Invest);
            var cost = decimal.Round(asset.Price * quantity, 2);
            var costInFinnies = (int)decimal.Ceiling(cost);

            if (investJar == null || investJar.Balance < costInFinnies)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("The Invest jar does not have enough Finnies.");
            }

            investJar.Balance -= costInFinnies;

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

            if (holding == null || holding.Quantity < quantity)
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

            var proceeds = (int)decimal.Floor(holding.Asset.Price * quantity);
            holding.Quantity -= quantity;
            investJar.Balance += proceeds;

            if (holding.Quantity == 0)
            {
                _context.HoldingTable.Remove(holding);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult.Success();
        }

        public async Task<List<Holding>> GetHoldingsAsync(int childId)
        {
            return await _context.HoldingTable
                .Include(h => h.Asset)
                .Where(h => h.ChildID == childId)
                .OrderBy(h => h.Asset.Symbol)
                .ToListAsync();
        }
    }
}
