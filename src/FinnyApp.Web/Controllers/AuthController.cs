using System.Security.Claims;
using FinnyApp.BLL.Interfaces;
using FinnyApp.Web.ViewModels.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers
{
    public class AuthController : Controller
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet("parent/join")]
        public IActionResult ParentJoin()
        {
            return View();
        }

        [HttpGet("parent/login")]
        public IActionResult ParentLogin()
        {
            return View();
        }

        [HttpGet("child/login")]
        public IActionResult ChildLogin()
        {
            return View();
        }

        [HttpPost("parent/join")]
        public async Task<IActionResult> ParentJoin(ParentJoinViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await _authService.ParentJoin(model.Name, model.Email, model.Password);
                TempData["SuccessMessage"] = "Your account has been created. Please log in.";
                return RedirectToAction(nameof(ParentLogin));
            }
            catch (InvalidOperationException exception)
            {
                ModelState.AddModelError(nameof(model.Email), exception.Message);
                return View(model);
            }
        }

        [HttpPost("parent/login")]
        public async Task<IActionResult> ParentLogin(ParentLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var parent = await _authService.ParentLogin(model.Email, model.Password);
                await HttpContext.SignOutAsync("FinnyChildCookie");

                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, parent.ID.ToString()),
                    new(ClaimTypes.Name, parent.Name),
                    new(ClaimTypes.Role, "Parent")
                };
                var identity = new ClaimsIdentity(claims, "FinnyParentCookie");
                await HttpContext.SignInAsync("FinnyParentCookie", new ClaimsPrincipal(identity));
                return RedirectToAction("ParentDashboard", "Parent");
            }
            catch (UnauthorizedAccessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
                return View(model);
            }
        }

        [HttpPost("child/login")]
        public async Task<IActionResult> ChildLogin(ChildLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var child = await _authService.ChildLogin(model.ParentEmail, model.PIN);
                await HttpContext.SignOutAsync("FinnyParentCookie");

                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, child.ID.ToString()),
                    new(ClaimTypes.Name, child.Name),
                    new(ClaimTypes.Role, "Child")
                };
                var identity = new ClaimsIdentity(claims, "FinnyChildCookie");
                await HttpContext.SignInAsync("FinnyChildCookie", new ClaimsPrincipal(identity));
                return RedirectToAction("ChildDashboard", "Child");
            }
            catch (UnauthorizedAccessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
                return View(model);
            }
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("FinnyParentCookie");
            await HttpContext.SignOutAsync("FinnyChildCookie");
            return RedirectToAction("Home", "Global");
        }
    }
}
