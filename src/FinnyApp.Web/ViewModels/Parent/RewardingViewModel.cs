using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Parent;

public class RewardingViewModel
{
    public CreateRewardViewModel NewReward { get; set; } = new();
    public List<Reward> Rewards { get; set; } = new();
}
