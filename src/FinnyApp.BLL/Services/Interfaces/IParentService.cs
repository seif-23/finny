using FinnyApp.BLL.Models;
using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.Services.Interfaces;

public interface IParentService
{
    Task<List<Child>> GetParentChildrenAsync(int parentId);
    Task<ServiceResult<Child>> CreateChildAsync(int parentId, string name, string pin);
    Task<List<ChildTaskProgress>> GetParentTasksAsync(int parentId);
    Task<List<ChildTaskProgress>> GetPendingApprovalsAsync(int parentId);
    Task<ServiceResult<Tasks>> CreateTaskAsync(int parentId, string title, string description, int childId, int rewardAmount);
    Task<ServiceResult> UpdateTaskAsync(int parentId, int taskId, string title, string description, int childId, int rewardAmount);
    Task<ServiceResult> DeleteTaskAsync(int parentId, int taskId);
    Task<ServiceResult> ApproveTaskAsync(int parentId, int progressId);
    Task<ServiceResult> RejectTaskAsync(int parentId, int progressId);
    Task<List<Reward>> GetParentRewardsAsync(int parentId);
    Task<ServiceResult<Reward>> CreateRewardAsync(int parentId, string title, int finniesCost);
    Task<ServiceResult> UpdateRewardAsync(int parentId, int rewardId, string title, int finniesCost);
    Task<ServiceResult> DeleteRewardAsync(int parentId, int rewardId);
    Task<List<ChildGoalProgress>> GetParentGoalsAsync(int parentId);
    Task<ServiceResult<Goal>> CreateGoalAsync(int parentId, int childId, string title, int taskAmountToFinish);
    Task<ServiceResult> UpdateGoalAsync(int parentId, int goalId, int childId, string title, int taskAmountToFinish);
    Task<ServiceResult> DeleteGoalAsync(int parentId, int goalId);
}
