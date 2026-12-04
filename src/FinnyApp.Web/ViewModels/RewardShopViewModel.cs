using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ModelViews;

public class RewardShopViewModel
{
    public int Finnies { get; set; }
    public required IReadOnlyList<Reward> Rewards { get; set; }
    public required IReadOnlyList<ChildRewardSelection> Selections { get; set; }
}
