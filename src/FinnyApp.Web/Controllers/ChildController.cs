using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers
{
    // [Authorize(AuthenticationSchemes = "FinnyChildCookie", Roles = "Child")]
    public class ChildController : Controller
    {
        // GET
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

        [Route("/child/goal")]
        [HttpGet]
        public async Task<IActionResult> Goal()
        {
            return View();
        }

        // POST

    }
}
