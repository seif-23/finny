using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Parent;

public class ParentDashboardViewModel
{
    public List<FinnyApp.DAL.Database.Entities.Child> Children { get; set; } = new();
    public List<ChildTaskProgress> PendingApprovals { get; set; } = new();
    public List<ChildRewardSelection> PendingRewards { get; set; } = new();
    public List<ParentDashboardStatistics> Statistics { get; set; } = new();
    public CreateChildViewModel NewChild { get; set; } = new();
}
