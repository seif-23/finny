
using System.Security.Claims;
using FinnyApp.BLL.Services;
using FinnyApp.BLL.Services.Interfaces;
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
        private readonly IJarService _jarService;

        public ParentController(ParentService parentService, IJarService jarService)
        {
            _parentService = parentService;
            _jarService = jarService;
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

            ViewBag.Children = await _parentService.GetParentChildrenAsync(parentId);

            var goals = await _parentService.GetParentGoalProgressAsync(parentId);

            return View(goals);
        }

        [HttpPost]
        public async Task<IActionResult> CreateGoal(
            [Bind(Prefix = "CreateGoal")] CreateGoalViewModel model)
        {
            var parentId = GetParentId();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please provide valid goal details and select a child.";
                return RedirectToAction(nameof(Admin));
            }

            var result = await _parentService.CreateGoalAsync(
                parentId,
                model.Title,
                model.Amount,
                model.ChildId);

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
        public async Task<IActionResult> UpdateGoal(
            int goalId,
            string title,
            int amount,
            int childId)
        {
            var parentId = GetParentId();

            var result = await _parentService.UpdateGoalAsync(
                parentId,
                goalId,
                title,
                amount,
                childId);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Goal updated.";
            }

            return RedirectToAction(nameof(Goaling));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteGoal(int goalId)
        {
            var parentId = GetParentId();

            var result = await _parentService.DeleteGoalAsync(parentId, goalId);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Goal deleted.";
            }

            return RedirectToAction(nameof(Goaling));
        }

        [Route("/Admin/JarSettings")]
        [HttpGet]
        public async Task<IActionResult> JarSettings()
        {
            var parentId = GetParentId();
            var children = await _parentService.GetParentChildrenAsync(parentId);

            var model = new JarSettingsViewModel();

            foreach (var child in children)
            {
                var jars = await _jarService.GetChildJarsAsync(child.ID);

                model.Children.Add(new ChildJarSettingsViewModel
                {
                    ChildId = child.ID,
                    ChildName = child.Name,
                    SavePercentage = jars.FirstOrDefault(j => j.Type == JarType.Save)?.Percentage ?? 40,
                    SpendPercentage = jars.FirstOrDefault(j => j.Type == JarType.Spend)?.Percentage ?? 30,
                    GivePercentage = jars.FirstOrDefault(j => j.Type == JarType.Give)?.Percentage ?? 10,
                    InvestPercentage = jars.FirstOrDefault(j => j.Type == JarType.Invest)?.Percentage ?? 20
                });
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateJarSettings(int childId, int save, int spend, int give, int invest)
        {
            var parentId = GetParentId();
            var children = await _parentService.GetParentChildrenAsync(parentId);

            if (!children.Any(c => c.ID == childId))
            {
                TempData["ErrorMessage"] = "Invalid child.";
                return RedirectToAction(nameof(JarSettings));
            }

            var result = await _jarService.UpdateChildJarsAsync(childId, save, spend, give, invest);

            if (!result)
            {
                TempData["ErrorMessage"] = "The percentages must be valid and their total must equal 100%.";
            }
            else
            {
                TempData["SuccessMessage"] = "Jar settings updated successfully.";
            }

            return RedirectToAction(nameof(JarSettings));
        }
    }
}
