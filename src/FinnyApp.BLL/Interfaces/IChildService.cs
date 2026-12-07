using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces;

public interface IChildService
{
    Task<List<ChildTaskProgress>> GetChildTasksAsync(int childId);
    Task<ServiceResult<bool>> MarkTaskDoneAsync(int childId, int progressId);
    Task<Child?> GetChildByIdAsync(int childId);
    Task<List<FinniesTransaction>> GetChildTransactionsAsync(int childId);
    Task<List<ChildGoalProgress>> GetChildGoalsAsync(int childId);
    Task<List<ChildBadge>> GetChildBadgesAsync(int childId);
    Task<List<Reward>> GetAvailableRewardsAsync(int childId);
    Task<List<ChildRewardSelection>> GetRewardSelectionsAsync(int childId);
    Task<ServiceResult<bool>> RedeemRewardAsync(int childId, int rewardId);
}
