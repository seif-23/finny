using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.ViewModels.Dashboard
{
    public class ChildStatsViewModel
    {
        public int ChildId { get; set; }
        public string ChildName { get; set; } = string.Empty;
        public int Finnies { get; set; }
        public int TasksApprovedThisWeek { get; set; }
        public int FinniesEarnedThisWeek { get; set; }
        public List<Jar> Jars { get; set; } = new();
        public List<GoalStatsViewModel> Goals { get; set; } = new();
    }
}
