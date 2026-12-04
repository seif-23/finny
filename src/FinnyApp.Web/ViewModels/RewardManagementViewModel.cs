using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ModelViews;

public class RewardManagementViewModel
{
    public required IReadOnlyList<Reward> Rewards { get; set; }
    public required IReadOnlyList<Child> Children { get; set; }
    public string Title { get; set; } = string.Empty;
    public int FinniesCost { get; set; }
}
