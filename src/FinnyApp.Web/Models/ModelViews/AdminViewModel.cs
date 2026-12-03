using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews
{
    public class AdminViewModel
    {
        public CreateChildViewModel CreateChild { get; set; } = new();
        public CreateTaskViewModel CreateTask { get; set; } = new();
        public CreateGoalViewModel CreateGoal { get; set; } = new();
        public List<Child> Children { get; set; } = [];
        public List<ChildTaskProgress> PendingApprovals { get; set; } = [];
        public List<Reward> Rewards { get; set; } = [];
    }
}
