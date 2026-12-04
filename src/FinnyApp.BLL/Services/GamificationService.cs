using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services;

public class GamificationService : IGamificationService
{
    private const int ExperiencePerApprovedTask = 10;
    private readonly DContext _context;

    public GamificationService(DContext context)
    {
        _context = context;
    }

    public async Task AwardApprovedTaskAsync(int childId, DateTime approvedAt)
    {
        await _context.ChildTable
            .Where(child => child.ID == childId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(child => child.ExperiencePoints, child => child.ExperiencePoints + ExperiencePerApprovedTask));

        var child = await _context.ChildTable.FirstAsync(child => child.ID == childId);
        var approvedToday = child.LastApprovedAt?.Date == approvedAt.Date;
        var approvedYesterday = child.LastApprovedAt?.Date == approvedAt.Date.AddDays(-1);
        child.CurrentStreak = approvedToday ? child.CurrentStreak : approvedYesterday ? child.CurrentStreak + 1 : 1;
        child.LastApprovedAt = approvedAt;
        child.Level = child.ExperiencePoints / 100 + 1;

        var approvedCount = await _context.ChildTaskProgressTable
            .CountAsync(progress => progress.ChildID == childId && progress.Status == TaskProgressStatus.Approved);

        if (approvedCount >= 1)
        {
            await AddBadgeIfMissingAsync(childId, "first-task");
        }

        if (approvedCount >= 10)
        {
            await AddBadgeIfMissingAsync(childId, "ten-tasks");
        }

        if (approvedCount >= 50)
        {
            await AddBadgeIfMissingAsync(childId, "fifty-tasks");
        }

        if (child.CurrentStreak >= 7)
        {
            await AddBadgeIfMissingAsync(childId, "seven-day-streak");
        }
    }

    public Task<List<ChildBadge>> GetBadgesAsync(int childId) => _context.ChildBadgeTable
        .Where(badge => badge.ChildID == childId)
        .OrderBy(badge => badge.AwardedAt)
        .ToListAsync();

    private async Task AddBadgeIfMissingAsync(int childId, string code)
    {
        if (await _context.ChildBadgeTable.AnyAsync(badge => badge.ChildID == childId && badge.Code == code))
        {
            return;
        }

        _context.ChildBadgeTable.Add(new ChildBadge
        {
            ChildID = childId,
            Code = code,
            Child = null!
        });
    }
}
