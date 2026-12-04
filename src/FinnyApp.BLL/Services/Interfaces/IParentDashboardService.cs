using FinnyApp.BLL.Models;

namespace FinnyApp.BLL.Services.Interfaces;

public interface IParentDashboardService
{
    Task<IReadOnlyList<ChildDashboardSummary>> GetChildrenAsync(int parentId);
    Task<(int ApprovedTasks, int FinniesEarned)> GetWeeklyTotalsAsync(int parentId);
}
