using FinnyApp.BLL.Models;
using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public class ChildService : IChildService
    {
        private readonly DContext _context;

        public ChildService(DContext context)
        {
            _context = context;
        }

        public async Task<Child?> GetChildByIdAsync(int childId)
        {
            return await _context.ChildTable
                .FirstOrDefaultAsync(c => c.ID == childId);
        }

        public async Task<List<ChildTaskProgress>> GetChildTasksAsync(int childId)
        {
            return await _context.ChildTaskProgressTable
                .Include(p => p.Task)
                .Where(p => p.ChildID == childId)
                .OrderBy(p => p.Status)
                .ThenByDescending(p => p.ID)
                .ToListAsync();
        }

        public async Task<ServiceResult> MarkTaskDoneAsync(int childId, int progressId)
        {
            var progress = await _context.ChildTaskProgressTable
                .FirstOrDefaultAsync(p => p.ID == progressId && p.ChildID == childId);

            if (progress == null)
            {
                return ServiceResult.Fail("Task was not found.");
            }

            if (progress.Status != TaskProgressStatus.Assigned && progress.Status != TaskProgressStatus.Rejected)
            {
                return ServiceResult.Fail("This task cannot be marked as done in its current state.");
            }

            progress.Status = TaskProgressStatus.Done;
            progress.CompletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<List<ChildGoalProgress>> GetFamilyGoalsAsync(int childId)
        {
            var child = await _context.ChildTable.FirstOrDefaultAsync(candidate => candidate.ID == childId);
            if (child == null)
            {
                return [];
            }

            var familyGoals = await _context.GoalTable
                .Where(goal => goal.ParentID == child.ParentID && (goal.ChildID == childId || goal.ChildID == null))
                .ToListAsync();
            foreach (var goal in familyGoals)
            {
                if (!await _context.ChildGoalProgressTable.AnyAsync(progress => progress.ChildID == childId && progress.GoalID == goal.ID))
                {
                    _context.ChildGoalProgressTable.Add(new ChildGoalProgress
                    {
                        ChildID = childId,
                        Child = child,
                        Goal = goal,
                        TasksProgress = 0
                    });
                }
            }

            await _context.SaveChangesAsync();
            return await _context.ChildGoalProgressTable
                .Include(progress => progress.Goal)
                .Where(progress => progress.ChildID == childId)
                .OrderByDescending(progress => progress.ID)
                .ToListAsync();
        }

        public async Task<List<Reward>> GetAvailableRewardsAsync(int childId)
        {
            var parentId = await _context.ChildTable
                .Where(child => child.ID == childId)
                .Select(child => (int?)child.ParentID)
                .FirstOrDefaultAsync();
            if (parentId == null)
            {
                return [];
            }

            return await _context.RewardTable
                .Where(reward => reward.ParentID == parentId.Value)
                .OrderBy(reward => reward.FinniesCost)
                .ToListAsync();
        }

        public Task<List<ChildRewardSelection>> GetRewardSelectionsAsync(int childId) => _context.ChildRewardSelectionTable
            .Include(selection => selection.Reward)
            .Where(selection => selection.ChildID == childId)
            .OrderByDescending(selection => selection.ID)
            .ToListAsync();

        public async Task<ServiceResult> RedeemRewardAsync(int childId, int rewardId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var child = await _context.ChildTable
                .FirstOrDefaultAsync(c => c.ID == childId);
            if (child == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Child account was not found.");
            }

            var reward = await _context.RewardTable
                .FirstOrDefaultAsync(r => r.ID == rewardId && r.ParentID == child.ParentID);
            if (reward == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Reward was not found.");
            }

            if (child.Finnies < reward.FinniesCost)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Not enough Finnies to redeem this reward.");
            }

            child.Finnies -= reward.FinniesCost;

            _context.ChildRewardSelectionTable.Add(new ChildRewardSelection
            {
                Child = child,
                ChildID = childId,
                Reward = reward,
                RewardID = rewardId,
                Status = true
            });
            _context.FinniesTransactionTable.Add(new FinniesTransaction
            {
                Child = child,
                ChildID = childId,
                Amount = -reward.FinniesCost,
                Description = $"Redeemed reward: {reward.Title}",
                CreatedAt = DateTime.UtcNow,
                TaskID = null
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult.Success();
        }

        public async Task<List<FinniesTransaction>> GetChildTransactionsAsync(int childId)
        {
            return await _context.FinniesTransactionTable
                .Where(t => t.ChildID == childId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }
    }
}
