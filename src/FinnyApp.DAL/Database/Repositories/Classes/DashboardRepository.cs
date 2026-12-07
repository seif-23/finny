using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.DAL.Database.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.DAL.Database.Repositories.Classes
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly DataContext context;

        public DashboardRepository(DataContext _context)
        {
            context = _context;
        }

        public async Task<List<Child>> GetChildrenAsync(int parentId)
        {
            return await context.ChildTable
                .Where(c => c.ParentID == parentId)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<List<ChildTaskProgress>> GetApprovedTasksAsync(int childId, DateTime from)
        {
            return await context.ChildTaskProgressTable
                .AsNoTracking()
                .Where(p => p.ChildID == childId
                            && p.Status == TaskProgressStatus.Approved
                            && p.ReviewedAt >= from)
                .ToListAsync();
        }

        public async Task<List<FinniesTransaction>> GetTransactionsAsync(int childId, DateTime from)
        {
            return await context.FinniesTransactionTable
                .AsNoTracking()
                .Where(t => t.ChildID == childId && t.CreatedAt >= from)
                .ToListAsync();
        }

        public async Task<List<Goal>> GetGoalsAsync(int parentId)
        {
            return await context.GoalTable
                .Where(g => g.ParentID == parentId)
                .ToListAsync();
        }

        public async Task<List<ChildGoalProgress>> GetGoalProgressAsync(int childId)
        {
            return await context.ChildGoalProgressTable
                .AsNoTracking()
                .Include(p => p.Goal)
                .Where(p => p.ChildID == childId && p.Goal.ParentID == p.Child.ParentID)
                .OrderBy(p => p.Goal.Title)
                .ToListAsync();
        }

        public async Task<List<Holding>> GetHoldingsAsync(int childId)
        {
            return await context.HoldingTable
                .AsNoTracking()
                .Include(h => h.Asset)
                .Where(h => h.ChildID == childId)
                .OrderBy(h => h.Asset.Symbol)
                .ToListAsync();
        }
    }
}
