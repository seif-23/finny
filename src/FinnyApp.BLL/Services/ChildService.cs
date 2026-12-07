using System.Data;
using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services;

public class ChildService : IChildService
{
    private readonly DataContext _context;

    public ChildService(DataContext context)
    {
        _context = context;
    }

    public Task<List<ChildTaskProgress>> GetChildTasksAsync(int childId)
    {
        return _context.ChildTaskProgressTable.AsNoTracking().Include(progress => progress.Task)
            .Where(progress => progress.ChildID == childId).OrderByDescending(progress => progress.ID).ToListAsync();
    }

    public async Task<ServiceResult<bool>> MarkTaskDoneAsync(int childId, int progressId)
    {
        var changed = await _context.ChildTaskProgressTable
            .Where(progress => progress.ID == progressId && progress.ChildID == childId
                && (progress.Status == TaskProgressStatus.Assigned || progress.Status == TaskProgressStatus.Rejected))
            .ExecuteUpdateAsync(update => update.SetProperty(progress => progress.Status, TaskProgressStatus.Done)
                .SetProperty(progress => progress.CompletedAt, DateTime.UtcNow));
        return changed == 1
            ? ServiceResult<bool>.Success(true)
            : ServiceResult<bool>.Failure("This task cannot be submitted.");
    }

    public Task<Child?> GetChildByIdAsync(int childId)
    {
        return _context.ChildTable.AsNoTracking().FirstOrDefaultAsync(child => child.ID == childId);
    }

    public Task<List<FinniesTransaction>> GetChildTransactionsAsync(int childId)
    {
        return _context.FinniesTransactionTable.AsNoTracking().Where(item => item.ChildID == childId)
            .OrderByDescending(item => item.CreatedAt).ToListAsync();
    }

    public Task<List<ChildGoalProgress>> GetChildGoalsAsync(int childId)
    {
        return _context.ChildGoalProgressTable.AsNoTracking().Include(progress => progress.Goal)
            .Where(progress => progress.ChildID == childId).OrderBy(progress => progress.Goal.Title).ToListAsync();
    }

    public Task<List<ChildBadge>> GetChildBadgesAsync(int childId)
    {
        return _context.ChildBadgeTable.AsNoTracking().Where(badge => badge.ChildID == childId)
            .OrderBy(badge => badge.AwardedAt).ToListAsync();
    }

    public Task<List<ChildRewardSelection>> GetRewardSelectionsAsync(int childId)
    {
        return _context.ChildRewardSelectionTable.AsNoTracking().Include(selection => selection.Reward)
            .Where(selection => selection.ChildID == childId).OrderByDescending(selection => selection.ID).ToListAsync();
    }

    public async Task<List<Reward>> GetAvailableRewardsAsync(int childId)
    {
        var child = await _context.ChildTable.AsNoTracking().FirstOrDefaultAsync(item => item.ID == childId);
        if (child == null) return new List<Reward>();
        return await _context.RewardTable.AsNoTracking().Where(reward => reward.ParentID == child.ParentID)
            .OrderBy(reward => reward.FinniesCost).ToListAsync();
    }

    public async Task<ServiceResult<bool>> RedeemRewardAsync(int childId, int rewardId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var child = await _context.ChildTable.FirstOrDefaultAsync(item => item.ID == childId);
        var reward = child == null ? null : await _context.RewardTable.FirstOrDefaultAsync(item =>
            item.ID == rewardId && item.ParentID == child.ParentID);
        if (child == null || reward == null)
            return ServiceResult<bool>.Failure("Reward was not found.");

        var changed = await _context.ChildTable.Where(item => item.ID == childId && item.Finnies >= reward.FinniesCost)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Finnies, item => item.Finnies - reward.FinniesCost));
        if (changed != 1) return ServiceResult<bool>.Failure("You do not have enough Finnies for this reward.");

        await _context.Entry(child).ReloadAsync();
        var jars = await _context.JarTable.Where(jar => jar.ChildID == childId).OrderBy(jar => jar.Type).ToListAsync();
        var remaining = reward.FinniesCost;
        foreach (var jar in jars)
        {
            var deduction = Math.Min(jar.Balance, remaining);
            jar.Balance -= deduction;
            remaining -= deduction;
        }

        _context.ChildRewardSelectionTable.Add(new ChildRewardSelection
        {
            ChildID = childId,
            Child = child,
            RewardID = reward.ID,
            Reward = reward,
            Status = false
        });
        _context.FinniesTransactionTable.Add(new FinniesTransaction
        {
            ChildID = childId,
            Child = child,
            Amount = -reward.FinniesCost,
            Description = "Reward: " + reward.Title
        });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult<bool>.Success(true);
    }
}
