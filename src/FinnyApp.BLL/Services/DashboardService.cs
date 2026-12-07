using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;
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
            var earnings = transactions.Where(item => item.Amount > 0).ToList();
            var jars = await _jarService.GetChildJarsAsync(child.ID);
            var holdings = await _repository.GetHoldingsAsync(child.ID);
            result.Add(new ParentDashboardStatistics
            {
                Child = child,
                TasksApprovedThisWeek = approvedTasks.Count,
                FinniesEarnedThisWeek = earnings.Sum(item => item.Amount),
                Jars = jars,
                DailyActivity = Enumerable.Range(0, 7).Select(offset => weekStart.AddDays(offset)).Select(day => new DailyActivity
                {
                    Date = day,
                    TasksApproved = approvedTasks.Count(item => item.ReviewedAt?.Date == day),
                    FinniesEarned = earnings.Where(item => item.CreatedAt.Date == day).Sum(item => item.Amount)
                }).ToList(),
                Goals = await _repository.GetGoalProgressAsync(child.ID),
                Holdings = holdings,
                InvestJarBalance = jars.FirstOrDefault(jar => jar.Type == JarType.Invest)?.Balance ?? 0,
                HoldingsValue = holdings.Sum(holding => holding.Quantity * holding.Asset.Price),
                HoldingsCost = holdings.Sum(holding => holding.Quantity * holding.AverageCost)
            });
        }
        return result;
    }
}
