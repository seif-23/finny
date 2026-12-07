using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces;

public interface IParentService
{
    Task<ServiceResult<Child>> CreateChildAsync(int parentId, string name, string pin);
    Task<List<Child>> GetChildrenAsync(int parentId);
    Task<ServiceResult<Tasks>> CreateTaskAsync(int parentId, string title, string description, int childId, int rewardAmount);
    Task<ServiceResult<Tasks>> CreateTaskForChildrenAsync(int parentId, string title, string description, IEnumerable<int> childIds, int rewardAmount);
    Task<ServiceResult<bool>> AssignTaskToChildrenAsync(int parentId, int taskId, IEnumerable<int> childIds);
    Task<ServiceResult<bool>> UpdateTaskAsync(int parentId, int taskId, string title, string description, int childId, int rewardAmount);
    Task<ServiceResult<bool>> DeleteTaskAsync(int parentId, int taskId);
    Task<List<ChildTaskProgress>> GetParentTasksAsync(int parentId);
    Task<List<ChildTaskProgress>> GetPendingApprovalsAsync(int parentId);
    Task<ServiceResult<bool>> ApproveTaskAsync(int parentId, int progressId);
    Task<ServiceResult<bool>> RejectTaskAsync(int parentId, int progressId);
    Task<ServiceResult<Goal>> CreateGoalAsync(int parentId, string title, int tasksToFinish, int? childId);
    Task<List<Goal>> GetGoalsAsync(int parentId);
    Task<ServiceResult<bool>> UpdateGoalAsync(int parentId, int goalId, string title, int tasksToFinish, int? childId);
    Task<ServiceResult<bool>> DeleteGoalAsync(int parentId, int goalId);
    Task<ServiceResult<Reward>> CreateRewardAsync(int parentId, string title, int finniesCost);
    Task<List<Reward>> GetRewardsAsync(int parentId);
    Task<List<ChildRewardSelection>> GetPendingRewardSelectionsAsync(int parentId);
    Task<ServiceResult<bool>> ApproveRewardSelectionAsync(int parentId, int selectionId);
}
