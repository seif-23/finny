using System.Text.RegularExpressions;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public partial class ParentService
    {
        private readonly DContext _context;
        private readonly IPasswordHasher<Child> _childHasher;

        public ParentService(DContext context, IPasswordHasher<Child> childHasher)
        {
            _context = context;
            _childHasher = childHasher;
        }

        [GeneratedRegex(@"^\d{4}$")]
        private static partial Regex FourDigitPinRegex();

        public async Task<List<Child>> GetParentChildrenAsync(int parentId)
        {
            return await _context.ChildTable
                .Where(c => c.ParentID == parentId)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<ServiceResult<Child>> CreateChildAsync(int parentId, string name, string pin)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.ID == parentId);
            if (parent == null)
            {
                return ServiceResult<Child>.Fail("Parent account was not found.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return ServiceResult<Child>.Fail("Child name is required.");
            }

            if (!FourDigitPinRegex().IsMatch(pin ?? string.Empty))
            {
                return ServiceResult<Child>.Fail("PIN must be exactly 4 digits.");
            }

            var existingChildren = await _context.ChildTable
                .Where(c => c.ParentID == parentId)
                .ToListAsync();

            foreach (var existingChild in existingChildren)
            {
                var verification = _childHasher.VerifyHashedPassword(existingChild, existingChild.PIN, pin ?? string.Empty);
                if (verification != PasswordVerificationResult.Failed)
                {
                    return ServiceResult<Child>.Fail("This PIN is already assigned to another child.");
                }
            }

            var child = new Child
            {
                Name = name.Trim(),
                PIN = string.Empty,
                Finnies = 0,
                Parent = parent
            };

            child.PIN = _childHasher.HashPassword(child, pin!);

            _context.ChildTable.Add(child);
            await _context.SaveChangesAsync();

            return ServiceResult<Child>.Success(child);
        }

        public async Task<List<ChildTaskProgress>> GetParentTasksAsync(int parentId)
        {
            return await _context.ChildTaskProgressTable
                .Include(p => p.Task)
                .Include(p => p.Child)
                .Where(p => p.Task.ParentID == parentId)
                .OrderByDescending(p => p.ID)
                .ToListAsync();
        }

        public async Task<List<ChildTaskProgress>> GetPendingApprovalsAsync(int parentId)
        {
            return await _context.ChildTaskProgressTable
                .Include(p => p.Task)
                .Include(p => p.Child)
                .Where(p => p.Task.ParentID == parentId && p.Status == TaskProgressStatus.Done)
                .OrderBy(p => p.CompletedAt)
                .ToListAsync();
        }

        public async Task<ServiceResult<Tasks>> CreateTaskAsync(
            int parentId,
            string title,
            string description,
            int childId,
            int rewardAmount)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.ID == parentId);
            if (parent == null)
            {
                return ServiceResult<Tasks>.Fail("Parent account was not found.");
            }

            var child = await _context.ChildTable
                .FirstOrDefaultAsync(c => c.ID == childId && c.ParentID == parentId);

            if (child == null)
            {
                return ServiceResult<Tasks>.Fail("Selected child does not belong to your family.");
            }

            if (rewardAmount < 0)
            {
                return ServiceResult<Tasks>.Fail("Reward amount cannot be negative.");
            }

            var task = new Tasks
            {
                Parent = parent,
                Title = title.Trim(),
                Description = description.Trim(),
                RewardAmount = rewardAmount
            };

            _context.TaskTable.Add(task);

            var progress = new ChildTaskProgress
            {
                Task = task,
                Child = child,
                Status = TaskProgressStatus.Assigned
            };

            _context.ChildTaskProgressTable.Add(progress);
            await _context.SaveChangesAsync();

            return ServiceResult<Tasks>.Success(task);
        }

        public async Task<ServiceResult> UpdateTaskAsync(
            int parentId,
            int taskId,
            string title,
            string description,
            int childId,
            int rewardAmount)
        {
            var task = await _context.TaskTable
                .FirstOrDefaultAsync(t => t.ID == taskId && t.ParentID == parentId);

            if (task == null)
            {
                return ServiceResult.Fail("Task was not found.");
            }

            var child = await _context.ChildTable
                .FirstOrDefaultAsync(c => c.ID == childId && c.ParentID == parentId);

            if (child == null)
            {
                return ServiceResult.Fail("Selected child does not belong to your family.");
            }

            if (rewardAmount < 0)
            {
                return ServiceResult.Fail("Reward amount cannot be negative.");
            }

            task.Title = title.Trim();
            task.Description = description.Trim();
            task.RewardAmount = rewardAmount;

            // Preserve existing progress for all children; only add assignment if missing.
            var existingProgress = await _context.ChildTaskProgressTable
                .FirstOrDefaultAsync(p => p.TaskID == taskId && p.ChildID == childId);

            if (existingProgress == null)
            {
                _context.ChildTaskProgressTable.Add(new ChildTaskProgress
                {
                    Task = task,
                    Child = child,
                    Status = TaskProgressStatus.Assigned
                });
            }

            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteTaskAsync(int parentId, int taskId)
        {
            var task = await _context.TaskTable
                .FirstOrDefaultAsync(t => t.ID == taskId && t.ParentID == parentId);

            if (task == null)
            {
                return ServiceResult.Fail("Task was not found.");
            }

            var linkedTransactions = await _context.FinniesTransactionTable
                .Where(t => t.TaskID == taskId)
                .ToListAsync();

            foreach (var tx in linkedTransactions)
            {
                tx.TaskID = null;
            }

            var progressRecords = await _context.ChildTaskProgressTable
                .Where(p => p.TaskID == taskId)
                .ToListAsync();

            _context.ChildTaskProgressTable.RemoveRange(progressRecords);
            _context.TaskTable.Remove(task);

            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> ApproveTaskAsync(int parentId, int progressId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var submission = await _context.ChildTaskProgressTable
                .AsNoTracking()
                .Where(p => p.ID == progressId && p.Task.ParentID == parentId)
                .Select(p => new
                {
                    p.ID,
                    p.ChildID,
                    p.TaskID,
                    p.Task.Title,
                    p.Task.RewardAmount
                })
                .FirstOrDefaultAsync();

            if (submission == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Task submission was not found.");
            }

            // Atomic conditional transition prevents concurrent double-approval on SQL Server.
            var reviewedAt = DateTime.UtcNow;
            var updatedProgressRows = await _context.ChildTaskProgressTable
                .Where(p => p.ID == progressId
                            && p.Task.ParentID == parentId
                            && p.Status == TaskProgressStatus.Done)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Status, TaskProgressStatus.Approved)
                    .SetProperty(p => p.ReviewedAt, reviewedAt));

            if (updatedProgressRows == 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Only completed tasks waiting for approval can be approved.");
            }

            // Atomic balance increment prevents lost updates under concurrent approvals for the same child.
            var updatedChildRows = await _context.ChildTable
                .Where(c => c.ID == submission.ChildID && c.ParentID == parentId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.Finnies, c => c.Finnies + submission.RewardAmount));

            if (updatedChildRows == 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Child account was not found.");
            }

            await new JarService(_context).DistributeAsync(submission.ChildID, submission.RewardAmount);

            _context.FinniesTransactionTable.Add(new FinniesTransaction
            {
                ChildID = submission.ChildID,
                TaskID = submission.TaskID,
                Amount = submission.RewardAmount,
                Description = $"Approved task: {submission.Title}",
                CreatedAt = reviewedAt,
                Child = null!
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // Keep any locally tracked entities in sync with the atomic SQL updates.
            var trackedProgress = _context.ChildTaskProgressTable.Local.FirstOrDefault(p => p.ID == progressId);
            if (trackedProgress != null)
            {
                await _context.Entry(trackedProgress).ReloadAsync();
            }

            var trackedChild = _context.ChildTable.Local.FirstOrDefault(c => c.ID == submission.ChildID);
            if (trackedChild != null)
            {
                await _context.Entry(trackedChild).ReloadAsync();
            }

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> RejectTaskAsync(int parentId, int progressId)
        {
            var exists = await _context.ChildTaskProgressTable
                .AsNoTracking()
                .AnyAsync(p => p.ID == progressId && p.Task.ParentID == parentId);

            if (!exists)
            {
                return ServiceResult.Fail("Task submission was not found.");
            }

            var reviewedAt = DateTime.UtcNow;
            var updatedRows = await _context.ChildTaskProgressTable
                .Where(p => p.ID == progressId
                            && p.Task.ParentID == parentId
                            && p.Status == TaskProgressStatus.Done)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Status, TaskProgressStatus.Rejected)
                    .SetProperty(p => p.ReviewedAt, reviewedAt));

            if (updatedRows == 0)
            {
                return ServiceResult.Fail("Only completed tasks waiting for approval can be rejected.");
            }

            var trackedProgress = _context.ChildTaskProgressTable.Local.FirstOrDefault(p => p.ID == progressId);
            if (trackedProgress != null)
            {
                await _context.Entry(trackedProgress).ReloadAsync();
            }

            return ServiceResult.Success();
        }

        public async Task<List<Reward>> GetParentRewardsAsync(int parentId)
        {
            return await _context.RewardTable
                .Where(r => r.ParentID == parentId)
                .OrderBy(r => r.Title)
                .ToListAsync();
        }

        public async Task<ServiceResult<Reward>> CreateRewardAsync(int parentId, string title, int finniesCost)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.ID == parentId);
            if (parent == null)
            {
                return ServiceResult<Reward>.Fail("Parent account was not found.");
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                return ServiceResult<Reward>.Fail("Reward title is required.");
            }

            if (finniesCost <= 0)
            {
                return ServiceResult<Reward>.Fail("Reward cost must be greater than zero.");
            }

            var reward = new Reward
            {
                Parent = parent,
                Title = title.Trim(),
                FinniesCost = finniesCost
            };

            _context.RewardTable.Add(reward);
            await _context.SaveChangesAsync();
            return ServiceResult<Reward>.Success(reward);
        }

        public async Task<ServiceResult> UpdateRewardAsync(int parentId, int rewardId, string title, int finniesCost)
        {
            var reward = await _context.RewardTable
                .FirstOrDefaultAsync(r => r.ID == rewardId && r.ParentID == parentId);

            if (reward == null)
            {
                return ServiceResult.Fail("Reward was not found.");
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                return ServiceResult.Fail("Reward title is required.");
            }

            if (finniesCost <= 0)
            {
                return ServiceResult.Fail("Reward cost must be greater than zero.");
            }

            reward.Title = title.Trim();
            reward.FinniesCost = finniesCost;
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteRewardAsync(int parentId, int rewardId)
        {
            var reward = await _context.RewardTable
                .FirstOrDefaultAsync(r => r.ID == rewardId && r.ParentID == parentId);

            if (reward == null)
            {
                return ServiceResult.Fail("Reward was not found.");
            }

            var selections = await _context.ChildRewardSelectionTable
                .Where(s => s.RewardID == rewardId)
                .ToListAsync();
            _context.ChildRewardSelectionTable.RemoveRange(selections);
            _context.RewardTable.Remove(reward);
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<List<Goal>> GetParentGoalsAsync(int parentId)
        {
            return await _context.GoalTable
                .Where(g => g.ParentID == parentId)
                .OrderByDescending(g => g.ID)
                .ToListAsync();
        }

        public async Task<ServiceResult<Goal>> CreateGoalAsync(int parentId, string title, int taskAmountToFinish)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.ID == parentId);
            if (parent == null)
            {
                return ServiceResult<Goal>.Fail("Parent account was not found.");
            }

            if (taskAmountToFinish <= 0)
            {
                return ServiceResult<Goal>.Fail("Goal target must be at least 1 task.");
            }

            var goal = new Goal
            {
                Parent = parent,
                Title = title.Trim(),
                TaskAmountToFinish = taskAmountToFinish
            };

            _context.GoalTable.Add(goal);
            await _context.SaveChangesAsync();

            return ServiceResult<Goal>.Success(goal);
        }
    }
}
