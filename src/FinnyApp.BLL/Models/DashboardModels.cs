namespace FinnyApp.BLL.Models;

public record JarSummary(string Type, int Balance, int Percentage);
public record GoalSummary(string Title, int Progress, int Target);

public class ChildDashboardSummary
{
    public int ChildId { get; set; }
    public required string ChildName { get; set; }
    public int Finnies { get; set; }
    public int ApprovedTasksThisWeek { get; set; }
    public required IReadOnlyList<JarSummary> Jars { get; set; }
    public required IReadOnlyList<GoalSummary> Goals { get; set; }
    public decimal InvestmentValue { get; set; }
    public decimal InvestmentProfitLoss { get; set; }
}
