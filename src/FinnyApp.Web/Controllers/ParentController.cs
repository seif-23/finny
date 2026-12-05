using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ViewModels;
using FinnyApp.Web.ViewModels.Parent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers
{
    // [Authorize(AuthenticationSchemes = "FinnyParentCookie", Roles = "Parent")]
    public class ParentController : Controller
    {
        // GET
        [HttpGet("/parent")]
        public IActionResult ParentDashboard()
        {
            return View();
        }

        [HttpGet("/parent/children")]
        public IActionResult Children()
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
    }
}
