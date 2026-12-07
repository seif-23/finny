using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Child;

public class RewardShopViewModel
{
    public int Finnies { get; set; }
    public List<Reward> Rewards { get; set; } = new();
    public List<ChildRewardSelection> Selections { get; set; } = new();
}
