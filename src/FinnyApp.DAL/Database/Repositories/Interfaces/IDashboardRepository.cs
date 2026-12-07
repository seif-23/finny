using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.DAL.Database.Repositories.Interfaces
{
    public interface IDashboardRepository
    {
        Task<List<Child>> GetChildrenAsync(int parentId);
        Task<List<ChildTaskProgress>> GetApprovedTasksAsync(int childId, DateTime from);
        Task<List<FinniesTransaction>> GetTransactionsAsync(int childId, DateTime from);
        Task<List<Goal>> GetGoalsAsync(int parentId);
        Task<List<ChildGoalProgress>> GetGoalProgressAsync(int childId);
        Task<List<Holding>> GetHoldingsAsync(int childId);
    }
}
