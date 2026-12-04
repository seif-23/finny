using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ModelViews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers
{
    [Authorize(AuthenticationSchemes = "FinnyParentCookie", Roles = "Parent")]
    public class ParentController : Controller
    {
        private readonly ParentService _parentService;
        private readonly JarService _jarService;
        private readonly ParentDashboardService _dashboardService;

        public ParentController(
            ParentService parentService,
            JarService jarService,
            ParentDashboardService dashboardService)
        {
            _parentService = parentService;
            _jarService = jarService;
            _dashboardService = dashboardService;
        }


        [Route("/Admin")]
        [HttpGet]
        public async Task<IActionResult> Admin()
        {
            return View();
        }

        [Route("/Admin/CreateChild")]
        [HttpPost]
        public async Task<IActionResult> CreateChild([Bind(Prefix = "CreateChild")] CreateChildViewModel model)
        {

            return RedirectToAction(nameof(Admin));
        }

        [Route("/Admin/Tasking")]
        [HttpGet]
        public async Task<IActionResult> Tasking()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateTask(CreateTaskViewModel model)
        {

            if (!ModelState.IsValid)
            {
                return RedirectToAction(nameof(Tasking));
            }

            return RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateTask(EditTaskViewModel model)
        {
           

            return RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTask(int taskId)
        {
            

            return RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task<IActionResult> ApproveTask(int progressId, string? returnTo = null)
        {
            

            return returnTo == nameof(Admin)
                ? RedirectToAction(nameof(Admin))
                : RedirectToAction(nameof(Tasking));
        }

        [HttpPost]
        public async Task RejectTask(int progressId, string? returnTo = null)
        {
        }

        [Route("/Admin/Goaling")]
        [HttpGet]
        public async Task<IActionResult> Goaling()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateGoal([Bind(Prefix = "CreateGoal")] CreateGoalViewModel model)
        {

            return RedirectToAction(nameof(Goaling));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateGoal(int goalId, int childId, string title, int amount)
        {
            return RedirectToAction(nameof(Goaling));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteGoal(int goalId)
        {
            return RedirectToAction(nameof(Goaling));
        }

        [Route("/Admin/Rewards")]
        [HttpGet]
        public async Task<IActionResult> Rewards()
        {
           return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateReward(string title, int finniesCost)
        {
            return RedirectToAction(nameof(Rewards));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateReward(int rewardId, string title, int finniesCost)
        {
            return RedirectToAction(nameof(Rewards));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteReward(int rewardId)
        {
            return RedirectToAction(nameof(Rewards));
        }

        [Route("/Admin/Jars")]
        [HttpGet]
        public async Task Jars(int? childId)
        {
        }

        [HttpPost]
        public async Task<IActionResult> UpdateJarSettings(int childId, int save, int spend, int give, int invest)
        {
            return RedirectToAction(nameof(Jars), new { childId });
        }

        [Route("/Admin/Dashboard")]
        [HttpGet]
        public async Task Dashboard()
        {
        }
    }
}
