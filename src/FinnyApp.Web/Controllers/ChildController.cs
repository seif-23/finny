using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ModelViews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers
{
    // [Authorize(AuthenticationSchemes = "FinnyChildCookie", Roles = "Child")]
    public class ChildController : Controller
    {
        private readonly ChildService _childService;
        private readonly JarService _jarService;
        private readonly SandboxService _sandboxService;
        private readonly GamificationService _gamificationService;

        public ChildController(
            ChildService childService,
            JarService jarService,
            SandboxService sandboxService,
            GamificationService gamificationService)
        {
            _childService = childService;
            _jarService = jarService;
            _sandboxService = sandboxService;
            _gamificationService = gamificationService;
        }


        [Route("/child")]
        [HttpGet]
        public async Task<IActionResult> ChildDashboard()
        {

            return View();
        }

        [Route("/child/task")]
        [HttpGet]
        public async Task<IActionResult> Task()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CompleteTask(int progressId)
        {
            return RedirectToAction(nameof(Task));
        }

        [Route("/child/goal")]
        [HttpGet]
        public async Task<IActionResult> Goal()
        {
            return View();
        }

        [Route("/Me/Rewards")]
        [HttpGet]
        public async Task<IActionResult> Rewards()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> RedeemReward(int rewardId)
        {
            return RedirectToAction(nameof(Rewards));
        }

        [Route("/Me/Transfer")]
        [HttpGet]
        public async Task<IActionResult> Transfer()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Transfer(JarTransferViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            return RedirectToAction(nameof(Transfer));
        }

        [Route("/Me/Sandbox")]
        [HttpGet]
        public async Task<IActionResult> Sandbox()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> BuyAsset(AssetTradeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return RedirectToAction(nameof(Sandbox));
            }

            return RedirectToAction(nameof(Sandbox));
        }

        [HttpPost]
        public async Task<IActionResult> SellAsset(AssetTradeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return RedirectToAction(nameof(Sandbox));
            }
            return RedirectToAction(nameof(Sandbox));
        }

        private async Task BuildSandboxViewModelAsync()
        {
        }
    }
}
