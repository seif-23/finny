using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Repositories.Interfaces;

namespace FinnyApp.BLL.Services;

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _repository;
    private readonly IJarService _jarService;

    public DashboardService(IDashboardRepository repository, IJarService jarService)
    {
        _repository = repository;
        _jarService = jarService;
    }

    public async Task<List<ParentDashboardStatistics>> GetParentDashboardAsync(int parentId)
    {
        var children = await _repository.GetChildrenAsync(parentId);
        var weekStart = DateTime.UtcNow.Date.AddDays(-6);
        var result = new List<ParentDashboardStatistics>();
        foreach (var child in children)
        {
            var approvedTasks = await _repository.GetApprovedTasksAsync(child.ID, weekStart);
            var transactions = await _repository.GetTransactionsAsync(child.ID, weekStart);
            result.Add(new ParentDashboardStatistics
            {
                Child = child,
                TasksApprovedThisWeek = approvedTasks.Count,
                FinniesEarnedThisWeek = transactions.Where(item => item.Amount > 0).Sum(item => item.Amount),
                Jars = await _jarService.GetChildJarsAsync(child.ID)
            });
        }
        return result;
    }
}
