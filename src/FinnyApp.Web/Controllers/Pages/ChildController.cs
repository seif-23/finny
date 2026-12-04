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
    [Authorize(AuthenticationSchemes = "FinnyChildCookie", Roles = "Child")]
    public class ChildController : Controller
    {
        private readonly IChildService _childService;
        private readonly IJarService _jarService;
        private readonly ISandboxService _sandboxService;
        private readonly IGamificationService _gamificationService;
        private readonly ICurrentUserService _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public ChildController(
            IChildService childService,
            IJarService jarService,
            ISandboxService sandboxService,
            IGamificationService gamificationService,
            ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _childService = childService;
            _jarService = jarService;
            _sandboxService = sandboxService;
            _gamificationService = gamificationService;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        private string LocalizeError(string? message) => _localizer[message ?? "UnexpectedErrorText"].Value;

        private int GetChildId() => _currentUser.UserId
            ?? throw new InvalidOperationException("Authenticated child ID claim is missing.");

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
            var jars = await _jarService.GetJarsAsync(childId);
            var portfolio = await _sandboxService.GetPortfolioSummaryAsync(childId);

            var vm = new ChildDashboardViewModel
            {
                Child = child,
                AssignedCount = tasks.Count(t => t.Status == TaskProgressStatus.Assigned || t.Status == TaskProgressStatus.Rejected),
                PendingApprovalCount = tasks.Count(t => t.Status == TaskProgressStatus.Done),
                ApprovedCount = tasks.Count(t => t.Status == TaskProgressStatus.Approved),
                Jars = jars,
                Badges = await _gamificationService.GetBadgesAsync(childId),
                InvestmentValue = portfolio.Value,
                InvestmentProfitLoss = portfolio.ProfitLoss,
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
                TempData["ErrorMessage"] = LocalizeError(result.ErrorMessage);
            }
            else
            {
                TempData["SuccessMessage"] = _localizer["TaskSentForApprovalToast"].Value;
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

        [Route("/Me/Rewards")]
        [HttpGet]
        public async Task<IActionResult> Rewards()
        {
            var childId = GetChildId();
            var child = await _childService.GetChildByIdAsync(childId);
            if (child == null)
            {
                return RedirectToAction("ChildLogin", "Global");
            }

            return View(new RewardShopViewModel
            {
                Finnies = child.Finnies,
                Rewards = await _childService.GetAvailableRewardsAsync(childId),
                Selections = await _childService.GetRewardSelectionsAsync(childId)
            });
        }

        [HttpPost]
        public async Task<IActionResult> RedeemReward(int rewardId)
        {
            var result = await _childService.RedeemRewardAsync(GetChildId(), rewardId);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                ? _localizer["RewardRedeemedToast"].Value
                : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Rewards));
        }

        [Route("/Me/Transfer")]
        [HttpGet]
        public async Task<IActionResult> Transfer()
        {
            return View(new JarTransferViewModel { Jars = await _jarService.GetJarsAsync(GetChildId()) });
        }

        [HttpPost]
        public async Task<IActionResult> Transfer(JarTransferViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Jars = await _jarService.GetJarsAsync(GetChildId());
                return View(model);
            }

            var result = await _jarService.TransferAsync(GetChildId(), model.Source, model.Destination, model.Amount);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                ? _localizer["FinniesTransferredToast"].Value
                : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Transfer));
        }

        [Route("/Me/Sandbox")]
        [HttpGet]
        public async Task<IActionResult> Sandbox()
        {
            return View(await BuildSandboxViewModelAsync());
        }

        [HttpPost]
        public async Task<IActionResult> BuyAsset(AssetTradeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = _localizer["SelectValidAssetQuantity"].Value;
                return RedirectToAction(nameof(Sandbox));
            }

            var result = await _sandboxService.BuyAsync(GetChildId(), model.AssetId, model.Quantity);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                ? _localizer["AssetBoughtToast"].Value
                : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Sandbox));
        }

        [HttpPost]
        public async Task<IActionResult> SellAsset(AssetTradeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = _localizer["SelectValidAssetQuantity"].Value;
                return RedirectToAction(nameof(Sandbox));
            }

            var result = await _sandboxService.SellAsync(GetChildId(), model.AssetId, model.Quantity);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                ? _localizer["AssetSoldToast"].Value
                : LocalizeError(result.ErrorMessage);
            return RedirectToAction(nameof(Sandbox));
        }

        private async Task<SandboxViewModel> BuildSandboxViewModelAsync()
        {
            var childId = GetChildId();
            var assets = await _sandboxService.GetAssetsAsync();
            var holdings = await _sandboxService.GetHoldingsAsync(childId);
            var jars = await _jarService.GetJarsAsync(childId);
            var portfolio = await _sandboxService.GetPortfolioSummaryAsync(childId);
            return new SandboxViewModel
            {
                Assets = assets,
                Holdings = holdings,
                InvestBalance = jars.Single(jar => jar.Type == JarType.Invest).Balance,
                PortfolioValue = portfolio.Value,
                ProfitLoss = portfolio.ProfitLoss,
                PriceHistory = await _sandboxService.GetPriceHistoryAsync()
            };
        }
    }
}
