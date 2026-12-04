using FinnyApp.BLL;

namespace FinnyApp.BLL.Interfaces
{
    public interface IDashboardService
    {
        Task GetParentDashboardAsync(int parentId);
    }
}
