using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ModelViews;

public class SandboxViewModel
{
    public required IReadOnlyList<Asset> Assets { get; set; }
    public required IReadOnlyList<Holding> Holdings { get; set; }
    public int InvestBalance { get; set; }
    public decimal PortfolioValue { get; set; }
    public decimal ProfitLoss { get; set; }
    public required IReadOnlyDictionary<int, IReadOnlyList<AssetPriceHistory>> PriceHistory { get; set; }
}
