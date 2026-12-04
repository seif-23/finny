
using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.DAL.Entities;
using FinnyApp.Web;
using FinnyApp.Web.Models.ModelViews;
using FinnyApp.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace FinnyApp.Web.Controllers.Pages
{
    [Authorize(AuthenticationSchemes = "FinnyParentCookie", Roles = "Parent")]
    public class ParentController : Controller
    {
        private readonly IParentService _parentService;
        private readonly IJarService _jarService;
        private readonly IParentDashboardService _dashboardService;
        private readonly ICurrentUserService _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public ParentController(
            IParentService parentService,
            IJarService jarService,
            IParentDashboardService dashboardService,
            ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _parentService = parentService;
            _jarService = jarService;
            _dashboardService = dashboardService;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        private string LocalizeError(string? message) => _localizer[message ?? "UnexpectedErrorText"].Value;

        private int GetParentId() => _currentUser.UserId
            ?? throw new InvalidOperationException("Authenticated parent ID claim is missing.");

        [Route("/Admin")]
        [HttpGet]
        public async Task<IActionResult> Admin()
        {
            var parentId = GetParentId();
            var model = new AdminViewModel
            {
                Children = await _parentService.GetParentChildrenAsync(parentId),
                PendingApprovals = await _parentService.GetPendingApprovalsAsync(parentId)
            };
            return View(model);
        }

        [Route("/Admin/CreateChild")]
        [HttpPost]
        public async Task<IActionResult> CreateChild([Bind(Prefix = "CreateChild")] CreateChildViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                var vm = new AdminViewModel
                {
                    CreateChild = model,
                    Children = await _parentService.GetParentChildrenAsync(parentId),
                    PendingApprovals = await _parentService.GetPendingApprovalsAsync(parentId)
                };
                return View("Admin", vm);
            }

            var result = await _parentService.CreateChildAsync(parentId, model.Name, model.PIN);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["ChildAddedToast", result.Data!.Name].Value;
            }

            return RedirectToAction(nameof(Admin));
        }

        [Route("/Admin/Tasking")]
        [HttpGet]
        public async Task<IActionResult> Tasking()
        {
            var parentId = GetParentId();
            ViewBag.Children = await _parentService.GetParentChildrenAsync(parentId);
            ViewBag.PendingApprovals = await _parentService.GetPendingApprovalsAsync(parentId);
            var tasks = await _parentService.GetParentTasksAsync(parentId);
            return View(tasks);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTask(CreateTaskViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = _localizer["TaskValidationError"].Value;
                return RedirectToAction(nameof(Tasking));
            }

            var result = await _parentService.CreateTaskAsync(
                parentId,
                model.Title,
                model.Detail,
                model.ChildId,
                model.RewardAmount);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["TaskCreated"].Value;
            }

            return RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateTask(EditTaskViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = _localizer["TaskValidationError"].Value;
                return RedirectToAction(nameof(Tasking));
            }

            var result = await _parentService.UpdateTaskAsync(
                parentId,
                model.TaskId,
                model.Title,
                model.Detail,
                model.ChildId,
                model.RewardAmount);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["TaskUpdated"].Value;
            }

            return RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTask(int taskId)
        {
            var parentId = GetParentId();
            var result = await _parentService.DeleteTaskAsync(parentId, taskId);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["TaskDeleted"].Value;
            }

            return RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> ApproveTask(int progressId, string? returnTo = null)
        {
            var parentId = GetParentId();
            var result = await _parentService.ApproveTaskAsync(parentId, progressId);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["TaskApprovedToast"].Value;
            }

            return returnTo == nameof(Admin)
                ? RedirectToAction(nameof(Admin))
                : RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> RejectTask(int progressId, string? returnTo = null)
        {
            var parentId = GetParentId();
            var result = await _parentService.RejectTaskAsync(parentId, progressId);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["TaskRejectedToast"].Value;
            }

            return returnTo == nameof(Admin)
                ? RedirectToAction(nameof(Admin))
                : RedirectToAction(nameof(Tasking));
        }

        [Route("/Admin/Goaling")]
        [HttpGet]
        public async Task<IActionResult> Goaling()
        {
            var parentId = GetParentId();
            return View(new GoalManagementViewModel
            {
                Goals = await _parentService.GetParentGoalsAsync(parentId),
                Children = await _parentService.GetParentChildrenAsync(parentId)
            });
        }

        [HttpPost]
        public async Task<IActionResult> CreateGoal([Bind(Prefix = "CreateGoal")] CreateGoalViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = _localizer["GoalValidationError"].Value;
                return RedirectToAction(nameof(Admin));
            }

            var result = await _parentService.CreateGoalAsync(parentId, model.ChildId, model.Title, model.Amount);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["GoalCreatedToast"].Value;
            }

            return RedirectToAction(nameof(Goaling));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateGoal(int goalId, int childId, string title, int amount)
        {
            var result = await _parentService.UpdateGoalAsync(GetParentId(), goalId, childId, title, amount);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                            ? _localizer["GoalUpdatedToast"].Value
                            : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Goaling));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteGoal(int goalId)
        {
            var result = await _parentService.DeleteGoalAsync(GetParentId(), goalId);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                            ? _localizer["GoalDeletedToast"].Value
                            : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Goaling));
        }

        [Route("/Admin/Rewards")]
        [HttpGet]
        public async Task<IActionResult> Rewards()
        {
            var parentId = GetParentId();
            return View(new RewardManagementViewModel
            {
                Rewards = await _parentService.GetParentRewardsAsync(parentId),
                Children = await _parentService.GetParentChildrenAsync(parentId)
            });
        }

        [HttpPost]
        public async Task<IActionResult> CreateReward(string title, int finniesCost)
        {
            var result = await _parentService.CreateRewardAsync(GetParentId(), title, finniesCost);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                            ? _localizer["RewardCreatedToast"].Value
                            : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Rewards));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateReward(int rewardId, string title, int finniesCost)
        {
            var result = await _parentService.UpdateRewardAsync(GetParentId(), rewardId, title, finniesCost);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                            ? _localizer["RewardUpdatedToast"].Value
                            : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Rewards));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteReward(int rewardId)
        {
            var result = await _parentService.DeleteRewardAsync(GetParentId(), rewardId);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                            ? _localizer["RewardDeletedToast"].Value
                            : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Rewards));
        }

        [Route("/Admin/Jars")]
        [HttpGet]
        public async Task<IActionResult> Jars(int? childId)
        {
            var children = await _parentService.GetParentChildrenAsync(GetParentId());
            var selected = children.FirstOrDefault(child => child.ID == childId) ?? children.FirstOrDefault();
            var jars = selected == null ? [] : await _jarService.GetJarsAsync(selected.ID);
            return View(new JarSettingsViewModel
            {
                Children = children,
                ChildId = selected?.ID ?? 0,
                Jars = jars,
                SavePercentage = jars.FirstOrDefault(jar => jar.Type == JarType.Save)?.Percentage ?? 40,
                SpendPercentage = jars.FirstOrDefault(jar => jar.Type == JarType.Spend)?.Percentage ?? 30,
                GivePercentage = jars.FirstOrDefault(jar => jar.Type == JarType.Give)?.Percentage ?? 10,
                InvestPercentage = jars.FirstOrDefault(jar => jar.Type == JarType.Invest)?.Percentage ?? 20
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateJarSettings(int childId, int save, int spend, int give, int invest)
        {
            var ownsChild = (await _parentService.GetParentChildrenAsync(GetParentId())).Any(child => child.ID == childId);
            if (!ownsChild)
            {
                TempData["ErrorMessage"] = _localizer["ChildOutsideFamily"].Value;
                return RedirectToAction(nameof(Jars));
            }

            var result = await _jarService.UpdatePercentagesAsync(childId, save, spend, give, invest);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                            ? _localizer["JarUpdatedToast"].Value
                            : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Jars), new { childId });
        }

        [Route("/Admin/Dashboard")]
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var parentId = GetParentId();
            var children = await _dashboardService.GetChildrenAsync(parentId);
            var weekly = await _dashboardService.GetWeeklyTotalsAsync(parentId);
            return View(new ParentDashboardViewModel
            {
                Children = children,
                ApprovedTasksThisWeek = weekly.ApprovedTasks,
                FinniesEarnedThisWeek = weekly.FinniesEarned
            });
        }
    }
}
