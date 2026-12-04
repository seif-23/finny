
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
                Parent = parent,
                Jars = JarService.CreateDefaultJars()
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
            await UpdateGoalProgressAsync(parentId, submission.ChildID);
            await new GamificationService(_context).AwardApprovedTaskAsync(submission.ChildID, reviewedAt);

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

        public async Task<List<ChildGoalProgress>> GetParentGoalsAsync(int parentId)
        {
            return await _context.ChildGoalProgressTable
                .Include(progress => progress.Goal)
                .Include(progress => progress.Child)
                .Where(progress => progress.Goal.ParentID == parentId)
                .OrderByDescending(progress => progress.ID)
                .ToListAsync();
        }

        public async Task<ServiceResult<Goal>> CreateGoalAsync(int parentId, int childId, string title, int taskAmountToFinish)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.ID == parentId);
            if (parent == null)
            {
                return ServiceResult<Goal>.Fail("Parent account was not found.");
            }

            if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
            {
                return ServiceResult<Goal>.Fail("Goal title is required and must be 200 characters or fewer.");
            }

            if (taskAmountToFinish <= 0)
            {
                return ServiceResult<Goal>.Fail("Goal target must be at least 1 task.");
            }

            var child = await _context.ChildTable.FirstOrDefaultAsync(candidate => candidate.ID == childId && candidate.ParentID == parentId);
            if (child == null)
            {
                return ServiceResult<Goal>.Fail("Selected child does not belong to your family.");
            }

            var goal = new Goal
            {
                Parent = parent,
                Child = child,
                ChildID = childId,
                Title = title.Trim(),
                TaskAmountToFinish = taskAmountToFinish
            };

            _context.GoalTable.Add(goal);
            _context.ChildGoalProgressTable.Add(new ChildGoalProgress
            {
                Child = child,
                Goal = goal,
                TasksProgress = 0
            });
            await _context.SaveChangesAsync();

            return ServiceResult<Goal>.Success(goal);
        }

        public async Task<ServiceResult> UpdateGoalAsync(int parentId, int goalId, int childId, string title, int taskAmountToFinish)
        {
            var goal = await _context.GoalTable.FirstOrDefaultAsync(candidate => candidate.ID == goalId && candidate.ParentID == parentId);
            if (goal == null)
            {
                return ServiceResult.Fail("Goal was not found.");
            }

            var child = await _context.ChildTable.FirstOrDefaultAsync(candidate => candidate.ID == childId && candidate.ParentID == parentId);
            if (child == null)
            {
                return ServiceResult.Fail("Selected child does not belong to your family.");
            }

            if (string.IsNullOrWhiteSpace(title) || title.Length > 200 || taskAmountToFinish <= 0)
            {
                return ServiceResult.Fail("Provide a valid goal title and a positive task target.");
            }

            goal.ChildID = childId;
            goal.Child = child;
            goal.Title = title.Trim();
            goal.TaskAmountToFinish = taskAmountToFinish;
            var progress = await _context.ChildGoalProgressTable.FirstOrDefaultAsync(item => item.GoalID == goalId);
            if (progress == null)
            {
                _context.ChildGoalProgressTable.Add(new ChildGoalProgress { Goal = goal, Child = child, TasksProgress = 0 });
            }
            else if (progress.ChildID != childId)
            {
                progress.ChildID = childId;
                progress.Child = child;
            }

            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteGoalAsync(int parentId, int goalId)
        {
            var goal = await _context.GoalTable.FirstOrDefaultAsync(candidate => candidate.ID == goalId && candidate.ParentID == parentId);
            if (goal == null)
            {
                return ServiceResult.Fail("Goal was not found.");
            }

            var progress = await _context.ChildGoalProgressTable.Where(item => item.GoalID == goalId).ToListAsync();
            _context.ChildGoalProgressTable.RemoveRange(progress);
            _context.GoalTable.Remove(goal);
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        private async Task UpdateGoalProgressAsync(int parentId, int childId)
        {
            var goals = await _context.GoalTable
                .Where(goal => goal.ParentID == parentId && (goal.ChildID == childId || goal.ChildID == null))
                .ToListAsync();

            foreach (var goal in goals)
            {
                var progress = await _context.ChildGoalProgressTable
                    .FirstOrDefaultAsync(item => item.GoalID == goal.ID && item.ChildID == childId);
                if (progress == null)
                {
                    _context.ChildGoalProgressTable.Add(new ChildGoalProgress
                    {
                        Goal = goal,
                        ChildID = childId,
                        Child = null!,
                        TasksProgress = Math.Min(1, goal.TaskAmountToFinish)
                    });
                }
                else if (progress.TasksProgress < goal.TaskAmountToFinish)
                {
                    progress.TasksProgress++;
                }
            }
        }
        public async Task<List<ChildGoalProgress>> GetParentGoalProgressAsync(int parentId)
        {
            return await _context.ChildGoalProgressTable
                .Include(p => p.Child)
                .Include(p => p.Goal)
                .Where(p => p.Goal.ParentID == parentId)
                .ToListAsync();
        }

        public async Task<List<FinniesTransaction>> GetParentTransactionsAsync(int parentId)
        {
            return await _context.FinniesTransactionTable
                .Include(t => t.Child)
                .Where(t => t.Child.ParentID == parentId)
                .OrderByDescending(t => t.CreatedAt)
                .Take(10)
                .ToListAsync();
        }

        public async Task<Dictionary<int, int>> GetParentTotalEarnedByChildAsync(int parentId)
        {
            return await _context.FinniesTransactionTable
                .Where(t => t.Child.ParentID == parentId && t.Amount > 0)
                .GroupBy(t => t.ChildID)
                .Select(g => new
                {
                    ChildId = g.Key,
                    TotalEarned = g.Sum(t => t.Amount)
                })
                .ToDictionaryAsync(
                    x => x.ChildId,
                    x => x.TotalEarned);
        }
    }
}
