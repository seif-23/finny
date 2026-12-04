using FinnyApp.BLL.ViewModels.Dashboard;

namespace FinnyApp.BLL.Services.Interfaces
{
    public interface IDashboardService
    {
        Task<List<ChildStatsViewModel>> GetParentDashboardAsync(int parentId);
    }
}
