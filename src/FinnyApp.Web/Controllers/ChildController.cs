using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FinnyApp.Web.Controllers
{
    public class ChildController : Controller
    {
        private readonly DataContext _context;
        private readonly ChildService _childService;
        public ChildController(DataContext context, ChildService childService)
        {
            _context = context;
            _childService = childService;
        }

        [Authorize(AuthenticationSchemes = "ChildCookie")]
        [HttpGet("/child")]
        public async Task<IActionResult> Playground()
        {
            var tasks = await _childService.GetTasks();
            return View(tasks);
        }

        [HttpGet("/child/login")]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost("/child/login")]
        public async Task<IActionResult> Login(ChildLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var child = await _childService.Login(model.Email, model.PIN);

            if (child != null)
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.Name, "Child"),
                    new(ClaimTypes.NameIdentifier, child.ID.ToString())
                };
                var identity = new ClaimsIdentity(claims, "ChildCookie");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };
                var principal = new ClaimsPrincipal(identity);
                await HttpContext.SignInAsync("ChildCookie", principal, authProperties);

                return RedirectToAction("Playground", "Child");
            }
            ModelState.AddModelError(string.Empty, "Invalid email or PIN");
            return View(model);
        }

        public async Task<IActionResult> FinishTask(string taskID)
        {
            var childID = await HttpContext.AuthenticateAsync("ChildCookie");
            var child = await _childService.GetChildById(int.Parse(childID.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0"));
            var task = await _childService.FinishTask(taskID, child);
            return Content("Task finished successfully");
        }
    }
}
