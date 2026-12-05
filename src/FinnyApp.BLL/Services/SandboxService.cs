using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services;

public class SandboxService : ISandboxService
{
    private readonly DataContext _context;

    public SandboxService(DataContext context)
    {
        _context = context;
    }

    public async Task<List<Asset>> GetAssetsAsync()
    {
        if (!await _context.AssetTable.AnyAsync())
        {
            _context.AssetTable.AddRange(
                new Asset { Symbol = "FIN", Name = "Finny Fund", Price = 10, RiskLevel = 1 },
                new Asset { Symbol = "GRO", Name = "Growth Fund", Price = 25, RiskLevel = 3 },
                new Asset { Symbol = "SAF", Name = "Savings Fund", Price = 5, RiskLevel = 1 });
            await _context.SaveChangesAsync();
        }
        return await _context.AssetTable.AsNoTracking().OrderBy(asset => asset.Symbol).ToListAsync();
    }

    public Task<List<Holding>> GetHoldingsAsync(int childId)
    {
        return _context.HoldingTable.AsNoTracking().Include(holding => holding.Asset)
            .Where(holding => holding.ChildID == childId).OrderBy(holding => holding.Asset.Symbol).ToListAsync();
    }

    public async Task<ServiceResult<bool>> BuyAsync(int childId, int assetId, decimal quantity)
    {
        if (quantity <= 0) return ServiceResult<bool>.Failure("Quantity must be greater than zero.");
        var childExists = await _context.ChildTable.AnyAsync(child => child.ID == childId);
        var asset = await _context.AssetTable.FirstOrDefaultAsync(item => item.ID == assetId);
        if (!childExists || asset == null || asset.Price <= 0)
            return ServiceResult<bool>.Failure("Child or investment was not found.");

        var investJar = await _context.JarTable.FirstOrDefaultAsync(jar => jar.ChildID == childId && jar.Type == JarType.Invest);
        if (investJar == null || investJar.Balance < decimal.ToInt32(decimal.Ceiling(asset.Price * quantity)))
            return ServiceResult<bool>.Failure("There are not enough Finnies in the Invest jar.");

        var cost = decimal.ToInt32(decimal.Ceiling(asset.Price * quantity));
        var holding = await _context.HoldingTable.FirstOrDefaultAsync(item => item.ChildID == childId && item.AssetID == assetId);
        investJar.Balance -= cost;
        if (holding == null)
        {
            var child = await _context.ChildTable.FindAsync(childId);
            if (child == null) return ServiceResult<bool>.Failure("Child was not found.");
            _context.HoldingTable.Add(new Holding
            {
                ChildID = childId,
                Child = child,
                AssetID = assetId,
                Asset = asset,
                Quantity = quantity,
                AverageCost = asset.Price
            });
        }
        else
        {
            holding.AverageCost = ((holding.AverageCost * holding.Quantity) + (asset.Price * quantity)) / (holding.Quantity + quantity);
            holding.Quantity += quantity;
        }
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<bool>> SellAsync(int childId, int assetId, decimal quantity)
    {
        if (quantity <= 0) return ServiceResult<bool>.Failure("Quantity must be greater than zero.");
        var holding = await _context.HoldingTable.Include(item => item.Asset)
            .FirstOrDefaultAsync(item => item.ChildID == childId && item.AssetID == assetId);
        if (holding == null || holding.Quantity < quantity)
            return ServiceResult<bool>.Failure("You do not own that quantity.");
        var investJar = await _context.JarTable.FirstOrDefaultAsync(jar => jar.ChildID == childId && jar.Type == JarType.Invest);
        if (investJar == null) return ServiceResult<bool>.Failure("Invest jar was not found.");

        investJar.Balance += decimal.ToInt32(decimal.Floor(holding.Asset.Price * quantity));
        holding.Quantity -= quantity;
        if (holding.Quantity == 0) _context.HoldingTable.Remove(holding);
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }
}
