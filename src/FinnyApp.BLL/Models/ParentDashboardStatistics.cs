using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Models;

public class ParentDashboardStatistics
{
    public Child Child { get; set; } = null!;
    public int TasksApprovedThisWeek { get; set; }
    public int FinniesEarnedThisWeek { get; set; }
    public List<Jar> Jars { get; set; } = new();

    // Last 7 days (oldest first, UTC dates), one entry per day.
    public List<DailyActivity> DailyActivity { get; set; } = new();

    public List<ChildGoalProgress> Goals { get; set; } = new();

    public List<Holding> Holdings { get; set; } = new();
    public int InvestJarBalance { get; set; }
    public decimal HoldingsValue { get; set; }
    public decimal HoldingsCost { get; set; }
    public decimal HoldingsGain => HoldingsValue - HoldingsCost;
}

public class DailyActivity
{
    public DateTime Date { get; set; }
    public int TasksApproved { get; set; }
    public int FinniesEarned { get; set; }
}
