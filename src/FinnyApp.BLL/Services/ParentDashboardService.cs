using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services;

public class ParentDashboardService
{
    private readonly DataContext _context;

    public ParentDashboardService(DataContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ChildDashboardSummary>> GetChildrenAsync(int parentId)
    {
        var weekStart = DateTime.UtcNow.Date.AddDays(-6);
        var children = await _context.ChildTable
            .Where(child => child.ParentID == parentId)
            .OrderBy(child => child.Name)
            .ToListAsync();
        var results = new List<ChildDashboardSummary>(children.Count);

        foreach (var child in children)
        {
            await new JarService(_context).GetJarsAsync(child.ID);
            var jars = await _context.JarTable
                .Where(jar => jar.ChildID == child.ID)
                .OrderBy(jar => jar.Type)
                .Select(jar => new JarSummary(jar.Type.ToString(), jar.Balance, jar.Percentage))
                .ToListAsync();
            var goals = await _context.ChildGoalProgressTable
                .Where(progress => progress.ChildID == child.ID)
                .Select(progress => new GoalSummary(progress.Goal.Title, progress.TasksProgress, progress.Goal.TaskAmountToFinish))
                .ToListAsync();
            var approvedThisWeek = await _context.ChildTaskProgressTable
                .CountAsync(progress => progress.ChildID == child.ID
                    && progress.Status == TaskProgressStatus.Approved
                    && progress.ReviewedAt >= weekStart);
            var holdings = await _context.HoldingTable
                .Include(holding => holding.Asset)
                .Where(holding => holding.ChildID == child.ID)
                .ToListAsync();
            var investmentValue = holdings.Sum(holding => holding.Quantity * holding.Asset.Price);
            var investmentCost = holdings.Sum(holding => holding.Quantity * holding.AverageCost);

            results.Add(new ChildDashboardSummary
            {
                ChildId = child.ID,
                ChildName = child.Name,
                Finnies = child.Finnies,
                ApprovedTasksThisWeek = approvedThisWeek,
                Jars = jars,
                Goals = goals,
                InvestmentValue = investmentValue,
                InvestmentProfitLoss = investmentValue - investmentCost
            });
        }

        return results;
    }

    public async Task<(int ApprovedTasks, int FinniesEarned)> GetWeeklyTotalsAsync(int parentId)
    {
        var weekStart = DateTime.UtcNow.Date.AddDays(-6);
        var childIds = _context.ChildTable.Where(child => child.ParentID == parentId).Select(child => child.ID);
        var approved = await _context.ChildTaskProgressTable
            .Where(progress => childIds.Contains(progress.ChildID)
                && progress.Status == TaskProgressStatus.Approved
                && progress.ReviewedAt >= weekStart)
            .Select(progress => new { progress.ID, progress.Task.RewardAmount })
            .ToListAsync();

        return (approved.Count, approved.Sum(progress => progress.RewardAmount));
    }
}
