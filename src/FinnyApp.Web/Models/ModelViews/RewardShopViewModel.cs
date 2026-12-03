using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews;

public class RewardShopViewModel
{
    public int Finnies { get; set; }
    public required IReadOnlyList<Reward> Rewards { get; set; }
    public required IReadOnlyList<ChildRewardSelection> Selections { get; set; }
}
