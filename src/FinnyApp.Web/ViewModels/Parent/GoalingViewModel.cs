using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Parent;

public class GoalingViewModel
{
    public CreateGoalViewModel NewGoal { get; set; } = new();
    public List<FinnyApp.DAL.Database.Entities.Child> Children { get; set; } = new();
    public List<Goal> Goals { get; set; } = new();
}
