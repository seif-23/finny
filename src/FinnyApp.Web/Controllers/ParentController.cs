using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ModelViews;
using FinnyApp.Web.ViewModels.Parent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers
{
    // [Authorize(AuthenticationSchemes = "FinnyParentCookie", Roles = "Parent")]
    public class ParentController : Controller
    {
        private readonly ParentService _parentService;

        public ParentController(
            ParentService parentService,
            JarService jarService,
            ParentDashboardService dashboardService)
        {
            _parentService = parentService;
        }

        // GET
        [HttpGet("/parent")]
        public IActionResult ParentDashboard()
        {
            return View();
        }

        [HttpGet("/parent/tasking")]
        public IActionResult Tasking()
        {
            return View();
        }

        [HttpGet("/parent/goaling")]
        public IActionResult Goaling()
        {
            return View();
        }

        [HttpGet("/parent/rewarding")]
        public IActionResult Rewarding()
        {
            return View();
        }


        // POST

        [HttpPost("/parent")]
        public IActionResult ParentDashboard(ParentDashboardViewModel model)
        {
            return View();
        }

        [HttpPost("/parent/tasking")]
        public IActionResult Tasking(ParentDashboardViewModel model)
        {
            return View();
        }

        [HttpPost("/parent/goaling")]
        public IActionResult Goaling(ParentDashboardViewModel model)
        {
            return View();
        }

        [HttpPost("/parent/rewarding")]
        public IActionResult Rewarding( ParentDashboardViewModel model)
        {
            return View();
        }

        // Methods





        // Trash
        /*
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
        */
    }
}
