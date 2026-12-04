using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public partial class ParentService
    {
        public async Task<ServiceResult> AssignTaskToChildrenAsync(int parentId, int taskId, IEnumerable<int> childIds)
        {
            var ids = childIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return ServiceResult.Fail("Select at least one child.");
            }

            var task = await _context.TaskTable
                .FirstOrDefaultAsync(t => t.ID == taskId && t.ParentID == parentId);

            if (task == null)
            {
                return ServiceResult.Fail("Task was not found.");
            }

            var children = await _context.ChildTable
                .Where(c => c.ParentID == parentId && ids.Contains(c.ID))
                .ToListAsync();

            if (children.Count != ids.Count)
            {
                return ServiceResult.Fail("One or more selected children do not belong to your family.");
            }

            var alreadyAssignedIds = await _context.ChildTaskProgressTable
                .Where(p => p.TaskID == taskId && ids.Contains(p.ChildID))
                .Select(p => p.ChildID)
                .ToListAsync();

            foreach (var child in children.Where(c => !alreadyAssignedIds.Contains(c.ID)))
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

        public async Task<ServiceResult<Tasks>> CreateTaskForChildrenAsync(
        int parentId,
        string title,
        string description,
        IEnumerable<int> childIds,
        int rewardAmount)
        {
            var ids = childIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return ServiceResult<Tasks>.Fail("Select at least one child.");
            }

            if (rewardAmount < 0)
            {
                return ServiceResult<Tasks>.Fail("Reward amount cannot be negative.");
            }

            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.ID == parentId);
            if (parent == null)
            {
                return ServiceResult<Tasks>.Fail("Parent account was not found.");
            }

            var children = await _context.ChildTable
                .Where(c => c.ParentID == parentId && ids.Contains(c.ID))
                .ToListAsync();

            if (children.Count != ids.Count)
            {
                return ServiceResult<Tasks>.Fail("One or more selected children do not belong to your family.");
            }

            var task = new Tasks
            {
                Parent = parent,
                Title = title.Trim(),
                Description = description.Trim(),
                RewardAmount = rewardAmount
            };

            _context.TaskTable.Add(task);

            foreach (var child in children)
            {
                _context.ChildTaskProgressTable.Add(new ChildTaskProgress
                {
                    Task = task,
                    Child = child,
                    Status = TaskProgressStatus.Assigned
                });
            }

            await _context.SaveChangesAsync();
            return ServiceResult<Tasks>.Success(task);
        }
    }
}