using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.ViewModels
{
    public class DashboardViewModel
    {
        public PostChild CreateChild { get; set; } = new();
        public PostTask CreateTask { get; set; } = new();
        public PostGoal CreateGoal { get; set; } = new();
        public GetChildren GetChildren { get; set; } = new();
        public GetTasks GetTasks { get; set; } = new();
        public GetGoals GetGoals { get; set; } = new();
        public GetChildGoalProgress GetChildGoalProgress { get; set; } = new();

    }


    // Post ViewModels
    public class PostChild
    {
        public string Name { get; set; } = "Finn";
        [Required]
        public string PIN { get; set; } = "j";
    }

    public class PostTask
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int Reward { get; set; }
    }

    public class PostGoal
    {
        public string? Title { get; set; }
        public int Target { get; set; }
        public List<int> cID { get; set; } = new();
    }

    // Get ViewModels
    public class GetChildren
    {
        public List<FinnyApp.DAL.Database.Entities.Child> Children { get; set; } = new();
    }

    public class GetTasks
    {
        public List<FinnyApp.DAL.Database.Entities.Task> Tasks { get; set; } = new();
    }

    public class GetGoals
    {
        public List<FinnyApp.DAL.Database.Entities.Goal> Goals { get; set; } = new();
    }

    public class GetChildGoalProgress
    {
        public int ChildId { get; set; }
    }
}
