using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public class ChildService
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

        public async Task<List<Goal>> GetFamilyGoalsAsync(int childId)
        {
            var child = await _context.ChildTable.FirstOrDefaultAsync(c => c.ID == childId);
            if (child == null)
            {
                return [];
            }

            return await _context.GoalTable
                .Where(g => g.ParentID == child.ParentID)
                .OrderByDescending(g => g.ID)
                .ToListAsync();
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
