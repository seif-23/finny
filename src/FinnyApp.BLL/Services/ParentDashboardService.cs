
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
