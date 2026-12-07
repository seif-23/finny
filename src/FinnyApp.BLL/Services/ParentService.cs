using System.Data;
using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services;

public class ParentService : IParentService
{
    private readonly DataContext _context;
    private readonly IPasswordHasher<Child> _childHasher;

    public ParentService(DataContext context, IPasswordHasher<Child> childHasher)
    {
        _context = context;
        _childHasher = childHasher;
    }

    public async Task<ServiceResult<Child>> CreateChildAsync(int parentId, string name, string pin)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            return ServiceResult<Child>.Failure("Child name must be between 1 and 100 characters.");
        }
        if (string.IsNullOrEmpty(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
        {
            return ServiceResult<Child>.Failure("PIN must be exactly four digits.");
        }

        var parent = await _context.ParentTable.FindAsync(parentId);
        if (parent == null)
        {
            return ServiceResult<Child>.Failure("Parent account was not found.");
        }

        var familyChildren = await _context.ChildTable.Where(child => child.ParentID == parentId).ToListAsync();
        if (familyChildren.Any(child => _childHasher.VerifyHashedPassword(child, child.PIN, pin) != PasswordVerificationResult.Failed))
        {
            return ServiceResult<Child>.Failure("Each child in a family must have a different PIN.");
        }

        var child = new Child
        {
            ParentID = parentId,
            Parent = parent,
            Name = name,
            PIN = string.Empty
        };
        child.PIN = _childHasher.HashPassword(child, pin);
        _context.ChildTable.Add(child);
        AddDefaultJars(child);
        await _context.SaveChangesAsync();
        return ServiceResult<Child>.Success(child);
    }

    public Task<List<Child>> GetChildrenAsync(int parentId)
    {
        return _context.ChildTable.Where(child => child.ParentID == parentId)
            .OrderBy(child => child.Name).ToListAsync();
    }

    public async Task<ServiceResult<Tasks>> CreateTaskAsync(int parentId, string title, string description, int childId, int rewardAmount)
    {
        return await CreateTaskForChildrenAsync(parentId, title, description, new[] { childId }, rewardAmount);
    }

    public async Task<ServiceResult<Tasks>> CreateTaskForChildrenAsync(int parentId, string title, string description, IEnumerable<int> childIds, int rewardAmount)
    {
        var ids = childIds.Distinct().ToList();
        var validation = ValidateTask(title, description, rewardAmount);
        if (validation != null) return ServiceResult<Tasks>.Failure(validation);
        if (ids.Count == 0) return ServiceResult<Tasks>.Failure("Select at least one child.");

        var children = await _context.ChildTable.Where(child => child.ParentID == parentId && ids.Contains(child.ID)).ToListAsync();
        if (children.Count != ids.Count) return ServiceResult<Tasks>.Failure("One or more selected children are not in your family.");
        var parent = await _context.ParentTable.FindAsync(parentId);
        if (parent == null) return ServiceResult<Tasks>.Failure("Parent account was not found.");

        var task = new Tasks
        {
            ParentID = parentId,
            Parent = parent,
            Title = title.Trim(),
            Description = description.Trim(),
            RewardAmount = rewardAmount
        };
        _context.TaskTable.Add(task);
        foreach (var child in children)
        {
            _context.ChildTaskProgressTable.Add(new ChildTaskProgress { Task = task, Child = child });
        }
        await _context.SaveChangesAsync();
        return ServiceResult<Tasks>.Success(task);
    }

    public async Task<ServiceResult<bool>> AssignTaskToChildrenAsync(int parentId, int taskId, IEnumerable<int> childIds)
    {
        var task = await _context.TaskTable.FirstOrDefaultAsync(item => item.ID == taskId && item.ParentID == parentId);
        if (task == null) return ServiceResult<bool>.Failure("Task was not found.");
        var ids = childIds.Distinct().ToList();
        if (ids.Count == 0) return ServiceResult<bool>.Failure("Select at least one child.");

        var children = await _context.ChildTable.Where(child => child.ParentID == parentId && ids.Contains(child.ID)).ToListAsync();
        if (children.Count != ids.Count) return ServiceResult<bool>.Failure("One or more selected children are not in your family.");
        var existingIds = await _context.ChildTaskProgressTable.Where(progress => progress.TaskID == taskId)
            .Select(progress => progress.ChildID).ToListAsync();
        foreach (var child in children.Where(child => !existingIds.Contains(child.ID)))
        {
            _context.ChildTaskProgressTable.Add(new ChildTaskProgress { Task = task, Child = child });
        }
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<bool>> UpdateTaskAsync(int parentId, int taskId, string title, string description, int childId, int rewardAmount)
    {
        var validation = ValidateTask(title, description, rewardAmount);
        if (validation != null) return ServiceResult<bool>.Failure(validation);
        var task = await _context.TaskTable.FirstOrDefaultAsync(item => item.ID == taskId && item.ParentID == parentId);
        var child = await _context.ChildTable.FirstOrDefaultAsync(item => item.ID == childId && item.ParentID == parentId);
        if (task == null || child == null) return ServiceResult<bool>.Failure("Task or child was not found.");

        task.Title = title.Trim();
        task.Description = description.Trim();
        task.RewardAmount = rewardAmount;
        var assignments = await _context.ChildTaskProgressTable.Where(progress => progress.TaskID == taskId).ToListAsync();
        var assignment = assignments.FirstOrDefault(progress => progress.ChildID == childId);
        foreach (var other in assignments.Where(progress => progress.ChildID != childId && progress.Status == TaskProgressStatus.Assigned))
        {
            _context.ChildTaskProgressTable.Remove(other);
        }
        if (assignment == null)
        {
            _context.ChildTaskProgressTable.Add(new ChildTaskProgress { Task = task, Child = child });
        }
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<bool>> DeleteTaskAsync(int parentId, int taskId)
    {
        var task = await _context.TaskTable.FirstOrDefaultAsync(item => item.ID == taskId && item.ParentID == parentId);
        if (task == null) return ServiceResult<bool>.Failure("Task was not found.");
        if (await _context.FinniesTransactionTable.AnyAsync(transaction => transaction.TaskID == taskId))
        {
            return ServiceResult<bool>.Failure("A task with reward history cannot be deleted.");
        }
        var assignments = await _context.ChildTaskProgressTable.Where(progress => progress.TaskID == taskId).ToListAsync();
        _context.ChildTaskProgressTable.RemoveRange(assignments);
        _context.TaskTable.Remove(task);
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }

    public Task<List<ChildTaskProgress>> GetParentTasksAsync(int parentId)
    {
        return _context.ChildTaskProgressTable.AsNoTracking()
            .Include(progress => progress.Task).Include(progress => progress.Child)
            .Where(progress => progress.Task.ParentID == parentId)
            .OrderByDescending(progress => progress.ID).ToListAsync();
    }

    public Task<List<ChildTaskProgress>> GetPendingApprovalsAsync(int parentId)
    {
        return _context.ChildTaskProgressTable.AsNoTracking()
            .Include(progress => progress.Task).Include(progress => progress.Child)
            .Where(progress => progress.Task.ParentID == parentId && progress.Status == TaskProgressStatus.Done)
            .OrderBy(progress => progress.CompletedAt).ToListAsync();
    }

    public async Task<ServiceResult<bool>> ApproveTaskAsync(int parentId, int progressId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var approvedAt = DateTime.UtcNow;
        var progress = await _context.ChildTaskProgressTable.AsNoTracking()
            .Where(item => item.ID == progressId && item.Task.ParentID == parentId && item.Child.ParentID == parentId
                && item.Status == TaskProgressStatus.Done)
            .Select(item => new { item.ID, item.ChildID, item.TaskID, Reward = item.Task.RewardAmount })
            .FirstOrDefaultAsync();
        if (progress == null) return ServiceResult<bool>.Failure("Task is not waiting for approval.");

        // Atomic Done -> Approved transition: only one request can approve a task, so rewards,
        // goal progress and XP below are applied exactly once per approved task.
        var changed = await _context.ChildTaskProgressTable.Where(item => item.ID == progressId
                && item.Task.ParentID == parentId && item.Child.ParentID == parentId && item.Status == TaskProgressStatus.Done)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, TaskProgressStatus.Approved)
                .SetProperty(item => item.ReviewedAt, approvedAt));
        if (changed != 1) return ServiceResult<bool>.Failure("Task is not waiting for approval.");

        var balanceChanged = await _context.ChildTable.Where(child => child.ID == progress.ChildID)
            .ExecuteUpdateAsync(update => update.SetProperty(child => child.Finnies, child => child.Finnies + progress.Reward));
        if (balanceChanged != 1) return ServiceResult<bool>.Failure("Child account was not found.");

        var child = await _context.ChildTable.Include(item => item.Parent).FirstAsync(item => item.ID == progress.ChildID);
        await _context.Entry(child).ReloadAsync();
        var jars = await _context.JarTable.Where(jar => jar.ChildID == child.ID).OrderBy(jar => jar.Type).ToListAsync();
        if (jars.Count == 0)
        {
            AddDefaultJars(child);
            await _context.SaveChangesAsync();
            jars = await _context.JarTable.Where(jar => jar.ChildID == child.ID).OrderBy(jar => jar.Type).ToListAsync();
        }
        var remaining = progress.Reward;
        for (var index = 0; index < jars.Count; index++)
        {
            var amount = index == jars.Count - 1 ? remaining : progress.Reward * jars[index].Percentage / 100;
            jars[index].Balance += amount;
            remaining -= amount;
        }
        _context.FinniesTransactionTable.Add(new FinniesTransaction
        {
            ChildID = child.ID,
            Child = child,
            TaskID = progress.TaskID,
            Amount = progress.Reward,
            Description = "Task reward"
        });

        // Only goals owned by the approving parent: the child's own goals and this family's shared goals.
        var goals = await _context.GoalTable
            .Where(goal => goal.ParentID == parentId && (goal.ChildID == child.ID || goal.ChildID == null))
            .ToListAsync();
        foreach (var goal in goals)
        {
            var goalProgress = await _context.ChildGoalProgressTable
                .FirstOrDefaultAsync(item => item.ChildID == child.ID && item.GoalID == goal.ID);
            if (goalProgress == null)
            {
                _context.ChildGoalProgressTable.Add(new ChildGoalProgress { Child = child, Goal = goal, TasksProgress = 1 });
            }
            else
            {
                goalProgress.TasksProgress++;
            }
        }

        await _context.SaveChangesAsync();
        await ApplyGamificationAsync(child, approvedAt);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<bool>> RejectTaskAsync(int parentId, int progressId)
    {
        var changed = await _context.ChildTaskProgressTable
            .Where(item => item.ID == progressId && item.Task.ParentID == parentId && item.Status == TaskProgressStatus.Done)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, TaskProgressStatus.Rejected)
                .SetProperty(item => item.ReviewedAt, DateTime.UtcNow));
        return changed == 1
            ? ServiceResult<bool>.Success(true)
            : ServiceResult<bool>.Failure("Task is not waiting for approval.");
    }

    public async Task<ServiceResult<Goal>> CreateGoalAsync(int parentId, string title, int tasksToFinish, int? childId)
    {
        title = title.Trim();
        if (title.Length == 0 || title.Length > 100 || tasksToFinish < 1)
            return ServiceResult<Goal>.Failure("Enter a goal name and a task count greater than zero.");
        var parent = await _context.ParentTable.FindAsync(parentId);
        if (parent == null) return ServiceResult<Goal>.Failure("Parent account was not found.");
        Child? child = null;
        if (childId.HasValue)
        {
            child = await _context.ChildTable.FirstOrDefaultAsync(item => item.ID == childId && item.ParentID == parentId);
            if (child == null) return ServiceResult<Goal>.Failure("Child was not found.");
        }
        var goal = new Goal { ParentID = parentId, Parent = parent, ChildID = childId, Child = child, Title = title, TaskAmountToFinish = tasksToFinish };
        _context.GoalTable.Add(goal);
        await _context.SaveChangesAsync();

        var children = child == null
            ? await _context.ChildTable.Where(item => item.ParentID == parentId).ToListAsync()
            : new List<Child> { child };
        foreach (var goalChild in children)
        {
            _context.ChildGoalProgressTable.Add(new ChildGoalProgress { Child = goalChild, Goal = goal, TasksProgress = 0 });
        }
        await _context.SaveChangesAsync();
        return ServiceResult<Goal>.Success(goal);
    }

    public Task<List<Goal>> GetGoalsAsync(int parentId)
    {
        return _context.GoalTable.AsNoTracking().Include(goal => goal.Child)
            .Where(goal => goal.ParentID == parentId).OrderBy(goal => goal.Title).ToListAsync();
    }

    public async Task<ServiceResult<bool>> UpdateGoalAsync(int parentId, int goalId, string title, int tasksToFinish, int? childId)
    {
        title = (title ?? string.Empty).Trim();
        if (title.Length == 0 || title.Length > 100 || tasksToFinish < 1)
            return ServiceResult<bool>.Failure("Enter a goal name and a task count greater than zero.");
        var goal = await _context.GoalTable.FirstOrDefaultAsync(item => item.ID == goalId && item.ParentID == parentId);
        if (goal == null) return ServiceResult<bool>.Failure("Goal was not found.");
        Child? child = null;
        if (childId.HasValue)
        {
            child = await _context.ChildTable.FirstOrDefaultAsync(item => item.ID == childId && item.ParentID == parentId);
            if (child == null) return ServiceResult<bool>.Failure("Child was not found.");
        }

        goal.Title = title;
        goal.TaskAmountToFinish = tasksToFinish;
        if (goal.ChildID != childId)
        {
            // Assignment changed: keep progress for children still covered by the goal,
            // drop it for children no longer covered and start new children at zero.
            goal.ChildID = childId;
            goal.Child = child;
            var coveredChildren = child == null
                ? await _context.ChildTable.Where(item => item.ParentID == parentId).ToListAsync()
                : new List<Child> { child };
            var coveredIds = coveredChildren.Select(item => item.ID).ToList();
            var progressRows = await _context.ChildGoalProgressTable.Where(item => item.GoalID == goal.ID).ToListAsync();
            _context.ChildGoalProgressTable.RemoveRange(progressRows.Where(item => !coveredIds.Contains(item.ChildID)));
            foreach (var coveredChild in coveredChildren.Where(item => progressRows.All(row => row.ChildID != item.ID)))
            {
                _context.ChildGoalProgressTable.Add(new ChildGoalProgress { Child = coveredChild, Goal = goal, TasksProgress = 0 });
            }
        }
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<bool>> DeleteGoalAsync(int parentId, int goalId)
    {
        var goal = await _context.GoalTable.FirstOrDefaultAsync(item => item.ID == goalId && item.ParentID == parentId);
        if (goal == null) return ServiceResult<bool>.Failure("Goal was not found.");
        var progressRows = await _context.ChildGoalProgressTable.Where(item => item.GoalID == goalId).ToListAsync();
        _context.ChildGoalProgressTable.RemoveRange(progressRows);
        _context.GoalTable.Remove(goal);
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<Reward>> CreateRewardAsync(int parentId, string title, int finniesCost)
    {
        title = title.Trim();
        if (title.Length == 0 || title.Length > 100 || finniesCost < 1)
            return ServiceResult<Reward>.Failure("Enter a reward name and a cost greater than zero.");
        var parent = await _context.ParentTable.FindAsync(parentId);
        if (parent == null) return ServiceResult<Reward>.Failure("Parent account was not found.");
        var reward = new Reward { ParentID = parentId, Parent = parent, Title = title, FinniesCost = finniesCost };
        _context.RewardTable.Add(reward);
        await _context.SaveChangesAsync();
        return ServiceResult<Reward>.Success(reward);
    }

    public Task<List<Reward>> GetRewardsAsync(int parentId)
    {
        return _context.RewardTable.AsNoTracking().Where(reward => reward.ParentID == parentId)
            .OrderBy(reward => reward.Title).ToListAsync();
    }

    public Task<List<ChildRewardSelection>> GetPendingRewardSelectionsAsync(int parentId)
    {
        return _context.ChildRewardSelectionTable.AsNoTracking().Include(selection => selection.Child)
            .Include(selection => selection.Reward)
            .Where(selection => selection.Reward.ParentID == parentId && !selection.Status)
            .OrderBy(selection => selection.ID).ToListAsync();
    }

    public async Task<ServiceResult<bool>> ApproveRewardSelectionAsync(int parentId, int selectionId)
    {
        var updated = await _context.ChildRewardSelectionTable
            .Where(selection => selection.ID == selectionId && selection.Reward.ParentID == parentId && !selection.Status)
            .ExecuteUpdateAsync(update => update.SetProperty(selection => selection.Status, true));
        return updated == 1
            ? ServiceResult<bool>.Success(true)
            : ServiceResult<bool>.Failure("Reward request was not found or was already reviewed.");
    }

    private static string? ValidateTask(string title, string description, int rewardAmount)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
            return "Task title is required and must be 200 characters or fewer.";
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 1000)
            return "Task details are required and must be 1000 characters or fewer.";
        if (rewardAmount < 0) return "Reward cannot be negative.";
        return null;
    }

    // Runs inside the ApproveTaskAsync transaction. The child row is already locked by the
    // Finnies update above, so concurrent approvals for the same child are applied one after another.
    private async Task ApplyGamificationAsync(Child child, DateTime approvedAt)
    {
        child.ExperiencePoints += GamificationRules.XpPerApprovedTask;
        child.Level = GamificationRules.GetLevel(child.ExperiencePoints);
        child.CurrentStreak = GamificationRules.GetStreakAfterApproval(child.CurrentStreak, child.LastApprovedAt, approvedAt);
        child.LastApprovedAt = approvedAt;

        // One "Task reward" ledger row exists per approved task (the current one is already saved).
        // The ledger is used instead of scanning task progress rows, which concurrent approvals may hold locked.
        var approvedTaskCount = await _context.FinniesTransactionTable
            .CountAsync(item => item.ChildID == child.ID && item.TaskID != null);
        var ownedCodes = await _context.ChildBadgeTable.Where(badge => badge.ChildID == child.ID)
            .Select(badge => badge.Code).ToListAsync();
        foreach (var badge in GamificationRules.GetEarnedBadges(approvedTaskCount, child.CurrentStreak)
                     .Where(badge => !ownedCodes.Contains(badge.Code)))
        {
            _context.ChildBadgeTable.Add(new ChildBadge { ChildID = child.ID, Child = child, Code = badge.Code, AwardedAt = approvedAt });
        }
    }

    private void AddDefaultJars(Child child)
    {
        _context.JarTable.AddRange(
            new Jar { Child = child, Type = JarType.Save, Percentage = 40 },
            new Jar { Child = child, Type = JarType.Spend, Percentage = 30 },
            new Jar { Child = child, Type = JarType.Give, Percentage = 10 },
            new Jar { Child = child, Type = JarType.Invest, Percentage = 20 });
    }
}
