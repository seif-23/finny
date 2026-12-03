namespace FinnyApp.Web.ViewModels
{
    public class DashboardViewModel
    {
        public CreateChild CreateChild { get; set; } = new();
        public CreateTask CreateTask { get; set; } = new();
        public CreateGoal CreateGoal { get; set; } = new();

    }

    public class CreateChild
    {
        public string Name { get; set; } = "Finn";
        public string PIN { get; set; } = "0000";
    }

    public class CreateTask
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int Reward { get; set; } = 15;
    }

    public class CreateGoal
    {
        public string? Title { get; set; }
        public int Target { get; set; }
    }
}
