using System.Security.Claims;
using FinnyApp.BLL.Interfaces;
using FinnyApp.Web.ViewModels.Parent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers;

[Authorize(AuthenticationSchemes = "FinnyParentCookie", Roles = "Parent")]
public class ParentController : Controller
{
    private readonly IParentService _parentService;
    private readonly IDashboardService _dashboardService;
    private readonly IJarService _jarService;

    public ParentController(IParentService parentService, IDashboardService dashboardService, IJarService jarService)
    {
        _parentService = parentService;
        _dashboardService = dashboardService;
        _jarService = jarService;
    }

    [HttpGet("/parent")]
    public async Task<IActionResult> ParentDashboard()
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        var model = new ParentDashboardViewModel
        {
            Children = await _parentService.GetChildrenAsync(parentId.Value),
            PendingApprovals = await _parentService.GetPendingApprovalsAsync(parentId.Value),
            PendingRewards = await _parentService.GetPendingRewardSelectionsAsync(parentId.Value),
            Statistics = await _dashboardService.GetParentDashboardAsync(parentId.Value)
        };
        return View(model);
    }

    [HttpGet("/parent/children")]
    public async Task<IActionResult> Children()
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        return View(new ChildrenViewModel { Children = await _parentService.GetChildrenAsync(parentId.Value) });
    }

    [HttpPost("/parent/children/create")]
    public async Task<IActionResult> CreateChild(CreateChildViewModel model)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Enter a child name and a valid four-digit PIN.";
            return RedirectToAction(nameof(Children));
        }
        var result = await _parentService.CreateChildAsync(parentId.Value, model.Name, model.PIN);
        SetMessage(result.Succeeded, result.Error ?? "Child added.");
        return RedirectToAction(nameof(Children));
    }

    [HttpGet("/parent/tasking")]
    public async Task<IActionResult> Tasking()
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        return View(new TaskingViewModel
        {
            Children = await _parentService.GetChildrenAsync(parentId.Value),
            Tasks = await _parentService.GetParentTasksAsync(parentId.Value)
        });
    }

    [HttpPost("/parent/tasking/create")]
    public async Task<IActionResult> CreateTask(CreateTaskViewModel model)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Enter the task details, choose a child, and set a valid reward.";
            return RedirectToAction(nameof(Tasking));
        }
        var result = await _parentService.CreateTaskForChildrenAsync(parentId.Value, model.Title, model.Description, model.ChildIds, model.RewardAmount);
        SetMessage(result.Succeeded, result.Error ?? "Task created.");
        return RedirectToAction(nameof(Tasking));
    }

    [HttpPost("/parent/tasking/update")]
    public async Task<IActionResult> UpdateTask(UpdateTaskViewModel model)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Check the task title, details, child, and reward.";
            return RedirectToAction(nameof(Tasking));
        }
        var result = await _parentService.UpdateTaskAsync(parentId.Value, model.TaskId, model.Title, model.Description, model.ChildId, model.RewardAmount);
        SetMessage(result.Succeeded, result.Error ?? "Task updated.");
        return RedirectToAction(nameof(Tasking));
    }

    [HttpPost("/parent/tasking/delete")]
    public async Task<IActionResult> DeleteTask(int taskId)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        var result = await _parentService.DeleteTaskAsync(parentId.Value, taskId);
        SetMessage(result.Succeeded, result.Error ?? "Task deleted.");
        return RedirectToAction(nameof(Tasking));
    }

    [HttpPost("/parent/tasking/approve")]
    public async Task<IActionResult> ApproveTask(int progressId)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        var result = await _parentService.ApproveTaskAsync(parentId.Value, progressId);
        SetMessage(result.Succeeded, result.Error ?? "Task approved and Finnies added.");
        return RedirectToAction(nameof(ParentDashboard));
    }

    [HttpPost("/parent/tasking/reject")]
    public async Task<IActionResult> RejectTask(int progressId)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        var result = await _parentService.RejectTaskAsync(parentId.Value, progressId);
        SetMessage(result.Succeeded, result.Error ?? "Task returned for another try.");
        return RedirectToAction(nameof(ParentDashboard));
    }

    [HttpPost("/parent/rewards/approve")]
    public async Task<IActionResult> ApproveReward(int selectionId)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        var result = await _parentService.ApproveRewardSelectionAsync(parentId.Value, selectionId);
        SetMessage(result.Succeeded, result.Error ?? "Reward request approved.");
        return RedirectToAction(nameof(ParentDashboard));
    }

    [HttpGet("/parent/goaling")]
    public async Task<IActionResult> Goaling()
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        return View(new GoalingViewModel
        {
            Children = await _parentService.GetChildrenAsync(parentId.Value),
            Goals = await _parentService.GetGoalsAsync(parentId.Value)
        });
    }

    [HttpPost("/parent/goaling/create")]
    public async Task<IActionResult> CreateGoal(CreateGoalViewModel model)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Enter a goal name and a positive task count.";
            return RedirectToAction(nameof(Goaling));
        }
        var result = await _parentService.CreateGoalAsync(parentId.Value, model.Title, model.TasksToFinish, model.ChildId);
        SetMessage(result.Succeeded, result.Error ?? "Goal created.");
        return RedirectToAction(nameof(Goaling));
    }

    [HttpPost("/parent/goaling/update")]
    public async Task<IActionResult> UpdateGoal(UpdateGoalViewModel model)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Enter a goal name (up to 100 characters) and a positive task count.";
            return RedirectToAction(nameof(Goaling));
        }
        var result = await _parentService.UpdateGoalAsync(parentId.Value, model.GoalId, model.Title, model.TasksToFinish, model.ChildId);
        SetMessage(result.Succeeded, result.Error ?? "Goal updated.");
        return RedirectToAction(nameof(Goaling));
    }

    [HttpPost("/parent/goaling/delete")]
    public async Task<IActionResult> DeleteGoal(int goalId)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        var result = await _parentService.DeleteGoalAsync(parentId.Value, goalId);
        SetMessage(result.Succeeded, result.Error ?? "Goal deleted.");
        return RedirectToAction(nameof(Goaling));
    }

    [HttpGet("/parent/jars")]
    public async Task<IActionResult> Jars()
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        var model = new JarSettingsViewModel();
        foreach (var child in await _parentService.GetChildrenAsync(parentId.Value))
        {
            model.Children.Add(new ChildJarSettingsViewModel { Child = child, Jars = await _jarService.GetChildJarsAsync(child.ID) });
        }
        return View(model);
    }

    [HttpPost("/parent/jars/update")]
    public async Task<IActionResult> UpdateJars(UpdateJarPercentagesViewModel model)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Each jar percentage must be a whole number between 0 and 100.";
            return RedirectToAction(nameof(Jars));
        }
        var result = await _jarService.UpdatePercentagesAsync(parentId.Value, model.ChildId, model.Save, model.Spend, model.Give, model.Invest);
        SetMessage(result.Succeeded, result.Error ?? "Jar percentages saved. They apply to future task rewards.");
        return RedirectToAction(nameof(Jars));
    }

    [HttpGet("/parent/rewarding")]
    public async Task<IActionResult> Rewarding()
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        return View(new RewardingViewModel { Rewards = await _parentService.GetRewardsAsync(parentId.Value) });
    }

    [HttpPost("/parent/rewarding/create")]
    public async Task<IActionResult> CreateReward(CreateRewardViewModel model)
    {
        var parentId = GetParentId();
        if (parentId == null) return Challenge("FinnyParentCookie");
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Enter a reward name and a positive Finnies cost.";
            return RedirectToAction(nameof(Rewarding));
        }
        var result = await _parentService.CreateRewardAsync(parentId.Value, model.Title, model.FinniesCost);
        SetMessage(result.Succeeded, result.Error ?? "Reward created.");
        return RedirectToAction(nameof(Rewarding));
    }

    private int? GetParentId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }

    private void SetMessage(bool succeeded, string message)
    {
        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] = message;
    }
}
