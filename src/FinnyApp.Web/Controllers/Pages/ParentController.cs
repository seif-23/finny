using System.Security.Claims;
using FinnyApp.BLL.Services;
using FinnyApp.Web.Models.ModelViews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinnyApp.Web.Services;
namespace FinnyApp.Web.Controllers.Pages
{
    [Authorize(AuthenticationSchemes = "FinnyParentCookie", Roles = "Parent")]
    public class ParentController : Controller
    {
        private readonly ParentService _parentService;
        private readonly RewardWebService _rewardService;

        public ParentController(ParentService parentService, RewardWebService rewardService)
        {
            _parentService = parentService;
            _rewardService = rewardService;
        }

        private int GetParentId()
        {
            var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idValue, out var parentId))
            {
                throw new InvalidOperationException("Authenticated parent ID claim is missing.");
            }

            return parentId;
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
            var goals = await _parentService.GetParentGoalsAsync(parentId);
            return View(goals);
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

            var result = await _parentService.CreateGoalAsync(parentId, model.Title, model.Amount);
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
        [Route("/Admin/Rewarding")]
        [HttpGet]
        public async Task<IActionResult> Rewarding()
        {
            var parentId = GetParentId();
            var vm = await _rewardService.GetParentRewardsAsync(parentId);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> CreateReward(CreateRewardViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please provide a valid reward title and Finnies cost.";
                return RedirectToAction(nameof(Rewarding));
            }

            var result = await _rewardService.CreateRewardAsync(parentId, model.Title, model.FinniesCost);
            if (!result.Succeeded)
                TempData["ErrorMessage"] = result.ErrorMessage;
            else
                TempData["SuccessMessage"] = "Reward created.";

            return RedirectToAction(nameof(Rewarding));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateReward(EditRewardViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please provide valid reward details.";
                return RedirectToAction(nameof(Rewarding));
            }

            var result = await _rewardService.UpdateRewardAsync(parentId, model.RewardId, model.Title, model.FinniesCost);
            if (!result.Succeeded)
                TempData["ErrorMessage"] = result.ErrorMessage;
            else
                TempData["SuccessMessage"] = "Reward updated.";

            return RedirectToAction(nameof(Rewarding));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteReward(int rewardId)
        {
            var parentId = GetParentId();
            var result = await _rewardService.DeleteRewardAsync(parentId, rewardId);

            if (!result.Succeeded)
                TempData["ErrorMessage"] = result.ErrorMessage;
            else
                TempData["SuccessMessage"] = "Reward deleted.";

            return RedirectToAction(nameof(Rewarding));
        }
    }
}
