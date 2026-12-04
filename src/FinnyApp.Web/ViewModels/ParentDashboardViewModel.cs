using FinnyApp.BLL.Models;

namespace FinnyApp.Web.ModelViews;

public class ParentDashboardViewModel
{
    public required IReadOnlyList<ChildDashboardSummary> Children { get; set; }
    public int ApprovedTasksThisWeek { get; set; }
    public int FinniesEarnedThisWeek { get; set; }
}
