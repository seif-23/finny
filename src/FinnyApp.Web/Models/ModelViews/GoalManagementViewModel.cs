using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews;

public class GoalManagementViewModel
{
    public required IReadOnlyList<ChildGoalProgress> Goals { get; set; }
    public required IReadOnlyList<Child> Children { get; set; }
}
