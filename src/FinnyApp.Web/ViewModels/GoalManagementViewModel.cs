using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ModelViews;

public class GoalManagementViewModel
{
    public required IReadOnlyList<ChildGoalProgress> Goals { get; set; }
    public required IReadOnlyList<Child> Children { get; set; }
}
