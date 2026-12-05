using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Models;

public class ParentDashboardStatistics
{
    public Child Child { get; set; } = null!;
    public int TasksApprovedThisWeek { get; set; }
    public int FinniesEarnedThisWeek { get; set; }
    public List<Jar> Jars { get; set; } = new();
}
