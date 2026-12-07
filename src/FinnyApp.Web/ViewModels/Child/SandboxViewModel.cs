using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Child;

public class SandboxViewModel
{
    public List<Asset> Assets { get; set; } = new();
    public List<Holding> Holdings { get; set; } = new();
    public int InvestBalance { get; set; }
    public int AssetId { get; set; }
    public decimal Quantity { get; set; } = 1;
}
