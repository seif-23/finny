namespace FinnyApp.BLL.ViewModels.Dashboard
{
    public class GoalStatsViewModel
    {
        public string Title { get; set; } = string.Empty;
        public int Done { get; set; }
        public int Target { get; set; }
        public int Percentage { get; set; }
    }
}
