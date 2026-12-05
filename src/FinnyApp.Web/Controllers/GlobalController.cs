using System.Security.Claims;
using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ViewModels.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers
{
    public class GlobalController : Controller
    {
        private readonly AuthService _authService;

        public GlobalController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpGet("/test")]
        public IActionResult Testing()
        {
            return View();
        }

        public IActionResult Home()
        {
            return View();
        }

        [Route("/Join")]
        [HttpGet]
        public IActionResult Join()
        {
            return View(new ParentJoinViewModel());
        }

        [Route("/Join")]
        [HttpPost]
        public async Task<IActionResult> Join(ParentJoinViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            return RedirectToAction("Admin", "Parent");
        }




        [Route("/Logout")]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("FinnyParentCookie");
            await HttpContext.SignOutAsync("FinnyChildCookie");
            return RedirectToAction(nameof(Home));
        }

        [Route("/Error")]
        public IActionResult Error()
        {
            return View();
        }

        private async Task SignInParentAsync(Parent parent)
        {
            // Ensure no stale child session remains active in the same browser.
            await HttpContext.SignOutAsync("FinnyChildCookie");

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, parent.ID.ToString()),
                new(ClaimTypes.Name, parent.Name),
                new(ClaimTypes.Email, parent.Email),
                new(ClaimTypes.Role, "Parent")
            };

            var identity = new ClaimsIdentity(claims, "FinnyParentCookie");
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync("FinnyParentCookie", principal);
        }

        private async Task SignInChildAsync(Child child)
        {
            // Ensure no stale parent session remains active in the same browser.
            await HttpContext.SignOutAsync("FinnyParentCookie");

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, child.ID.ToString()),
                new(ClaimTypes.Name, child.Name),
                new("ParentID", child.ParentID.ToString()),
                new(ClaimTypes.Role, "Child")
            };

            var identity = new ClaimsIdentity(claims, "FinnyChildCookie");
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync("FinnyChildCookie", principal);
        }
    }
}
