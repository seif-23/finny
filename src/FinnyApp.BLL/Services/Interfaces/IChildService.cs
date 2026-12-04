using FinnyApp.BLL.Models;
using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.Services.Interfaces;

public interface IChildService
{
    Task<Child?> GetChildByIdAsync(int childId);
    Task<List<ChildTaskProgress>> GetChildTasksAsync(int childId);
    Task<ServiceResult> MarkTaskDoneAsync(int childId, int progressId);
    Task<List<ChildGoalProgress>> GetFamilyGoalsAsync(int childId);
    Task<List<Reward>> GetAvailableRewardsAsync(int childId);
    Task<List<ChildRewardSelection>> GetRewardSelectionsAsync(int childId);
    Task<ServiceResult> RedeemRewardAsync(int childId, int rewardId);
    Task<List<FinniesTransaction>> GetChildTransactionsAsync(int childId);
}
