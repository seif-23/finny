using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Child;

public class ChildGoalsViewModel
{
    public List<ChildGoalItemViewModel> Goals { get; set; } = new();
    public int CompletedCount => Goals.Count(goal => goal.IsCompleted);
}

public class ChildGoalItemViewModel
{
    public int GoalId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsFamilyGoal { get; set; }
    public int Progress { get; set; }
    public int Target { get; set; }

    // Always between 0 and 100.
    public int Percent { get; set; }
    public bool IsCompleted { get; set; }

    public static ChildGoalItemViewModel From(ChildGoalProgress progress)
    {
        var target = Math.Max(0, progress.Goal.TaskAmountToFinish);
        var done = Math.Max(0, progress.TasksProgress);
        var percent = target == 0 ? 0 : (int)Math.Clamp((long)done * 100 / target, 0, 100);
        return new ChildGoalItemViewModel
        {
            GoalId = progress.GoalID,
            Title = progress.Goal.Title,
            IsFamilyGoal = progress.Goal.ChildID == null,
            Progress = Math.Min(done, target),
            Target = target,
            Percent = percent,
            IsCompleted = target > 0 && done >= target
        };
    }
}
