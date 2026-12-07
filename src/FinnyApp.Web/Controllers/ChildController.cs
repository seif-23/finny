using System.Security.Claims;
using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ViewModels.Child;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers;

[Authorize(AuthenticationSchemes = "FinnyChildCookie", Roles = "Child")]
public class ChildController : Controller
{
    private readonly IChildService _childService;
    private readonly IJarService _jarService;
    private readonly ISandboxService _sandboxService;

    public ChildController(IChildService childService, IJarService jarService, ISandboxService sandboxService)
    {
        _childService = childService;
        _jarService = jarService;
        _sandboxService = sandboxService;
    }

    [HttpGet("/child")]
    public async Task<IActionResult> ChildDashboard()
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        var child = await _childService.GetChildByIdAsync(childId.Value);
        if (child == null) return NotFound();
        var tasks = await _childService.GetChildTasksAsync(childId.Value);
        var earnedBadges = await _childService.GetChildBadgesAsync(childId.Value);
        return View(new ChildDashboardViewModel
        {
            Child = child,
            Tasks = tasks,
            Jars = await _jarService.GetChildJarsAsync(childId.Value),
            AssignedCount = tasks.Count(task => task.Status == TaskProgressStatus.Assigned || task.Status == TaskProgressStatus.Rejected),
            WaitingCount = tasks.Count(task => task.Status == TaskProgressStatus.Done),
            ApprovedCount = tasks.Count(task => task.Status == TaskProgressStatus.Approved),
            Level = child.Level,
            ExperiencePoints = child.ExperiencePoints,
            XpIntoLevel = GamificationRules.GetXpIntoCurrentLevel(child.ExperiencePoints),
            XpPerLevel = GamificationRules.XpPerLevel,
            Streak = GamificationRules.GetActiveStreak(child, DateTime.UtcNow),
            Badges = GamificationRules.Badges.Select(definition =>
            {
                var earned = earnedBadges.FirstOrDefault(badge => badge.Code == definition.Code);
                return new BadgeViewModel
                {
                    Code = definition.Code,
                    Name = definition.Name,
                    Description = definition.Description,
                    Earned = earned != null,
                    AwardedAt = earned?.AwardedAt
                };
            }).ToList()
        });
    }

    [HttpGet("/child/task")]
    public async Task<IActionResult> Task()
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        return View(await _childService.GetChildTasksAsync(childId.Value));
    }

    [HttpPost("/child/task/complete")]
    public async Task<IActionResult> CompleteTask(int progressId)
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        var result = await _childService.MarkTaskDoneAsync(childId.Value, progressId);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? "Task sent to your parent for approval."
            : result.Error;
        return RedirectToAction(nameof(Task));
    }

    [HttpGet("/child/goal")]
    public async Task<IActionResult> Goal()
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        var goals = await _childService.GetChildGoalsAsync(childId.Value);
        return View(new ChildGoalsViewModel { Goals = goals.Select(ChildGoalItemViewModel.From).ToList() });
    }

    [HttpGet("/child/rewards")]
    public async Task<IActionResult> Rewards()
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        var child = await _childService.GetChildByIdAsync(childId.Value);
        if (child == null) return NotFound();
        return View(new RewardShopViewModel
        {
            Finnies = child.Finnies,
            Rewards = await _childService.GetAvailableRewardsAsync(childId.Value),
            Selections = await _childService.GetRewardSelectionsAsync(childId.Value)
        });
    }

    [HttpPost("/child/rewards/redeem")]
    public async Task<IActionResult> RedeemReward(int rewardId)
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        var result = await _childService.RedeemRewardAsync(childId.Value, rewardId);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? "Reward redeemed. Your parent can now review it."
            : result.Error;
        return RedirectToAction(nameof(Rewards));
    }

    [HttpGet("/child/jars/transfer")]
    public async Task<IActionResult> Transfer()
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        return View(new JarTransferViewModel { Jars = await _jarService.GetChildJarsAsync(childId.Value) });
    }

    [HttpPost("/child/jars/transfer")]
    public async Task<IActionResult> Transfer(JarTransferViewModel model)
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        if (!ModelState.IsValid)
        {
            model.Jars = await _jarService.GetChildJarsAsync(childId.Value);
            return View(model);
        }
        var succeeded = await _jarService.TransferAsync(childId.Value, model.From, model.To, model.Amount);
        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] = succeeded
            ? "Finnies transferred."
            : "Check the jar balances and transfer amount.";
        return RedirectToAction(nameof(Transfer));
    }

    [HttpGet("/child/sandbox")]
    public async Task<IActionResult> Sandbox()
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        return View(await GetSandboxViewModel(childId.Value));
    }

    [HttpPost("/child/sandbox/buy")]
    public async Task<IActionResult> Buy(int assetId, decimal quantity)
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        var result = await _sandboxService.BuyAsync(childId.Value, assetId, quantity);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Investment purchased." : result.Error;
        return RedirectToAction(nameof(Sandbox));
    }

    [HttpPost("/child/sandbox/sell")]
    public async Task<IActionResult> Sell(int assetId, decimal quantity)
    {
        var childId = GetChildId();
        if (childId == null) return Challenge("FinnyChildCookie");
        var result = await _sandboxService.SellAsync(childId.Value, assetId, quantity);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Investment sold." : result.Error;
        return RedirectToAction(nameof(Sandbox));
    }

    private int? GetChildId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }

    private async Task<SandboxViewModel> GetSandboxViewModel(int childId)
    {
        var jars = await _jarService.GetChildJarsAsync(childId);
        return new SandboxViewModel
        {
            Assets = await _sandboxService.GetAssetsAsync(),
            Holdings = await _sandboxService.GetHoldingsAsync(childId),
            InvestBalance = jars.FirstOrDefault(jar => jar.Type == JarType.Invest)?.Balance ?? 0
        };
    }
}
