using FinnyApp.BLL.ViewModels.Dashboard;

namespace FinnyApp.BLL.Interfaces
{
    public interface IDashboardService
    {
        Task<List<ChildStatsViewModel>> GetParentDashboardAsync(int parentId);
    }
}
