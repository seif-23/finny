
using System.Security.Claims;
using FinnyApp.BLL.Services;
using FinnyApp.DAL.Entities;
using FinnyApp.Web.Models.ModelViews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers.Pages
{
    [Authorize(AuthenticationSchemes = "FinnyParentCookie", Roles = "Parent")]
    public class ParentController : Controller
    {
        private readonly ParentService _parentService;
        private readonly JarService _jarService;
        private readonly ParentDashboardService _dashboardService;
        private readonly ICurrentUserService _currentUser;

        public ParentController(
            ParentService parentService,
            JarService jarService,
            ParentDashboardService dashboardService,
            ICurrentUserService currentUser)
        {
            _parentService = parentService;
            _jarService = jarService;
            _dashboardService = dashboardService;
            _currentUser = currentUser;
        }

        private int GetParentId() => _currentUser.UserId
            ?? throw new InvalidOperationException("Authenticated parent ID claim is missing.");

        [Route("/Admin/Dashboard")]
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var parentId = GetParentId();

            var model = new ParentDashboardViewModel
            {
                Children = await _parentService.GetParentChildrenAsync(parentId),
                Tasks = await _parentService.GetParentTasksAsync(parentId),
                Goals = await _parentService.GetParentGoalsAsync(parentId),
                GoalProgress = await _parentService.GetParentGoalProgressAsync(parentId),
                RecentTransactions = await _parentService.GetParentTransactionsAsync(parentId),
                TotalEarnedByChild = await _parentService.GetParentTotalEarnedByChildAsync(parentId)
            };

            return View(model);
        }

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
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = $"{result.Data!.Name} was added to your family.";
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
                TempData["ErrorMessage"] = "Please fill in all required task fields correctly.";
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
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Task created and assigned.";
            }

            return RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateTask(EditTaskViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fill in all required task fields correctly.";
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
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Task updated.";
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
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Task deleted.";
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
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Task approved and Finnies awarded.";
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
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Task returned to child.";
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
                TempData["ErrorMessage"] = "Please provide a valid goal title and task count.";
                return RedirectToAction(nameof(Admin));
            }

            var result = await _parentService.CreateGoalAsync(parentId, model.ChildId, model.Title, model.Amount);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Goal created.";
            }

            return RedirectToAction(nameof(Goaling));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateGoal(int goalId, int childId, string title, int amount)
        {
            var result = await _parentService.UpdateGoalAsync(GetParentId(), goalId, childId, title, amount);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Goal updated." : result.ErrorMessage;
            return RedirectToAction(nameof(Goaling));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteGoal(int goalId)
        {
            var result = await _parentService.DeleteGoalAsync(GetParentId(), goalId);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Goal deleted." : result.ErrorMessage;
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
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Reward created." : result.ErrorMessage;
            return RedirectToAction(nameof(Rewards));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateReward(int rewardId, string title, int finniesCost)
        {
            var result = await _parentService.UpdateRewardAsync(GetParentId(), rewardId, title, finniesCost);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Reward updated." : result.ErrorMessage;
            return RedirectToAction(nameof(Rewards));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteReward(int rewardId)
        {
            var result = await _parentService.DeleteRewardAsync(GetParentId(), rewardId);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Reward deleted." : result.ErrorMessage;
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
                TempData["ErrorMessage"] = "Selected child does not belong to your family.";
                return RedirectToAction(nameof(Jars));
            }

            var result = await _jarService.UpdatePercentagesAsync(childId, save, spend, give, invest);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Jar allocations updated." : result.ErrorMessage;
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
