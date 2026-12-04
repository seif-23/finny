using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.BLL.ViewModels.Dashboard;
using FinnyApp.DAL.Repositories.Interfaces;

namespace FinnyApp.BLL.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IDashboardRepository dashboardRepo;
        private readonly IJarService jarService;

        public DashboardService(IDashboardRepository _dashboardRepo, IJarService _jarService)
        {
            dashboardRepo = _dashboardRepo;
            jarService = _jarService;
        }

        public async Task<List<ChildStatsViewModel>> GetParentDashboardAsync(int parentId)
        {
            var weekStart = DateTime.UtcNow.AddDays(-7);
            var children = await dashboardRepo.GetChildrenAsync(parentId);
            var goals = await dashboardRepo.GetGoalsAsync(parentId);
            var result = new List<ChildStatsViewModel>();

            foreach (var child in children)
            {
                var tasks = await dashboardRepo.GetApprovedTasksAsync(child.ID, weekStart);
                var transactions = await dashboardRepo.GetTransactionsAsync(child.ID, weekStart);
                var progress = await dashboardRepo.GetGoalProgressAsync(child.ID);

                var stats = new ChildStatsViewModel
                {
                    ChildId = child.ID,
                    ChildName = child.Name,
                    Finnies = child.Finnies,
                    TasksApprovedThisWeek = tasks.Count,
                    FinniesEarnedThisWeek = transactions.Where(t => t.Amount > 0).Sum(t => t.Amount),
                    Jars = await jarService.GetChildJarsAsync(child.ID)
                };

                foreach (var goal in goals)
                {
                    var done = progress.FirstOrDefault(p => p.GoalID == goal.ID)?.TasksProgress ?? 0;
                    var percentage = 0;
                    if (goal.TaskAmountToFinish > 0)
                    {
                        percentage = Math.Min(100, done * 100 / goal.TaskAmountToFinish);
                    }

                    stats.Goals.Add(new GoalStatsViewModel
                    {
                        Title = goal.Title,
                        Done = done,
                        Target = goal.TaskAmountToFinish,
                        Percentage = percentage
                    });
                }

                result.Add(stats);
            }

            return result;
        }
    }
}
