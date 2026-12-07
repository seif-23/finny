using FinnyApp.BLL.Models;

namespace FinnyApp.BLL.Interfaces;

public interface IDashboardService
{
    Task<List<ParentDashboardStatistics>> GetParentDashboardAsync(int parentId);
}
