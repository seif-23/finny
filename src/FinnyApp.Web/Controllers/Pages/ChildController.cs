using System.Security.Claims;
using FinnyApp.BLL.Services;
using FinnyApp.DAL.Entities;
using FinnyApp.Web.Models.ModelViews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinnyApp.Web.Services;
namespace FinnyApp.Web.Controllers.Pages
{
    [Authorize(AuthenticationSchemes = "FinnyChildCookie", Roles = "Child")]
    public class ChildController : Controller
    {
        private readonly ChildService _childService;
        private readonly RewardWebService _rewardService;

        public ChildController(ChildService childService, RewardWebService rewardService)
        {
            _childService = childService;
            _rewardService = rewardService;
          
        }

        private int GetChildId()
        {
            var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idValue, out var childId))
            {
                throw new InvalidOperationException("Authenticated child ID claim is missing.");
            }

            return childId;
        }

        [Route("/Me")]
        [HttpGet]
        public async Task<IActionResult> Me()
        {
            var childId = GetChildId();
            var child = await _childService.GetChildByIdAsync(childId);
            if (child == null)
            {
                return RedirectToAction("ChildLogin", "Global");
            }

            var tasks = await _childService.GetChildTasksAsync(childId);
            var transactions = await _childService.GetChildTransactionsAsync(childId);

            var vm = new ChildDashboardViewModel
            {
                Child = child,
                AssignedCount = tasks.Count(t => t.Status == TaskProgressStatus.Assigned || t.Status == TaskProgressStatus.Rejected),
                PendingApprovalCount = tasks.Count(t => t.Status == TaskProgressStatus.Done),
                ApprovedCount = tasks.Count(t => t.Status == TaskProgressStatus.Approved),
                RecentTransactions = transactions.Take(10).ToList()
            };

            return View(vm);
        }

        [Route("/Me/Task")]
        [HttpGet]
        public async Task<IActionResult> Task()
        {
            var childId = GetChildId();
            var tasks = await _childService.GetChildTasksAsync(childId);
            return View(tasks);
        }

        [HttpPost]
        public async Task<IActionResult> CompleteTask(int progressId)
        {
            var childId = GetChildId();
            var result = await _childService.MarkTaskDoneAsync(childId, progressId);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Great job! Your task was sent to your parent for approval.";
            }

            return RedirectToAction(nameof(Task));
        }

        [Route("/Me/Goal")]
        [HttpGet]
        public async Task<IActionResult> Goal()
        {
            var childId = GetChildId();
            var goals = await _childService.GetFamilyGoalsAsync(childId);
            return View(goals);
        }
        [Route("/Me/Reward")]
        [HttpGet]
        public async Task<IActionResult> Reward()
        {
            var childId = GetChildId();
            var vm = await _rewardService.GetChildRewardShopAsync(childId);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> RedeemReward(int rewardId)
        {
            var childId = GetChildId();
            var result = await _rewardService.RedeemRewardAsync(childId, rewardId);

            if (!result.Succeeded)
                TempData["ErrorMessage"] = result.ErrorMessage;
            else
                TempData["SuccessMessage"] = $"Reward redeemed! Your new balance is {result.Data} Finnies.";

            return RedirectToAction(nameof(Reward));
        }
    } 
}
