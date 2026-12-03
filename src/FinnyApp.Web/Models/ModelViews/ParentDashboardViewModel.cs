using FinnyApp.BLL.Models;

namespace FinnyApp.Web.Models.ModelViews;

public class ParentDashboardViewModel
{
    public required IReadOnlyList<ChildDashboardSummary> Children { get; set; }
    public int ApprovedTasksThisWeek { get; set; }
    public int FinniesEarnedThisWeek { get; set; }
﻿
using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews
{
    public class ParentDashboardViewModel
    {
        public List<Child> Children { get; set; } = [];
        public List<ChildTaskProgress> Tasks { get; set; } = [];
        public List<Goal> Goals { get; set; } = [];
        public List<ChildGoalProgress> GoalProgress { get; set; } = [];
        public List<FinniesTransaction> RecentTransactions { get; set; } = [];

        public Dictionary<int, int> TotalEarnedByChild { get; set; } = [];

        public int TotalChildren => Children.Count;
        public int TotalTasks => Tasks.Count;
        public int CompletedTasks => Tasks.Count(t => t.Status == TaskProgressStatus.Approved);
        public int PendingTasks => Tasks.Count(t => t.Status == TaskProgressStatus.Done);

        public int GetTotalEarned(int childId)
        {
            return TotalEarnedByChild.GetValueOrDefault(childId, 0);
        }

        public int GetGoalProgressPercentage(ChildGoalProgress progress)
        {
            if (progress.Goal.TaskAmountToFinish <= 0)
                return 0;

            var percentage = (double)progress.TasksProgress
                / progress.Goal.TaskAmountToFinish * 100;

            return Math.Min(100, (int)percentage);
        }
    }
}
