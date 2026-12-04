using FinnyApp.BLL.Interfaces;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.DAL.Database.Repositories.Interfaces;

namespace FinnyApp.BLL.Services
{
    public class DashboardService
    {
        private readonly IDashboardRepository dashboardRepo;
        private readonly IJarService jarService;

        public DashboardService(IDashboardRepository _dashboardRepo, IJarService _jarService)
        {
            dashboardRepo = _dashboardRepo;
            jarService = _jarService;
        }

        public async Task GetParentDashboardAsync(int parentId)
        {
            var weekStart = DateTime.UtcNow.AddDays(-7);
            var children = await dashboardRepo.GetChildrenAsync(parentId);
            var goals = await dashboardRepo.GetGoalsAsync(parentId);
            var result = new List<Child>();

            foreach (var child in children)
            {
                var tasks = await dashboardRepo.GetApprovedTasksAsync(child.ID, weekStart);
                var transactions = await dashboardRepo.GetTransactionsAsync(child.ID, weekStart);
                var progress = await dashboardRepo.GetGoalProgressAsync(child.ID);

                foreach (var goal in goals)
                {
                    var done = progress.FirstOrDefault(p => p.GoalID == goal.ID)?.TasksProgress ?? 0;
                    var percentage = 0;
                    if (goal.TaskAmountToFinish > 0)
                    {
                        percentage = Math.Min(100, done * 100 / goal.TaskAmountToFinish);
                    }
                }
            }
        }
    }
}
