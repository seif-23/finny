using System.Security.Claims;
using FinnyApp.BLL.Services;
using FinnyApp.DAL.Entities;
using FinnyApp.Web.Models.ModelViews;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers.Pages
{
    public class GlobalController : Controller
    {
        private readonly AuthService _authService;

        public GlobalController(AuthService authService)
        {
            _authService = authService;
        }

        public IActionResult Home()
        {
            return View();
        }

        [Route("/Join")]
        [HttpGet]
        public IActionResult Join()
        {
            return View(new JoinViewModel());
        }

        [Route("/Join")]
        [HttpPost]
        public async Task<IActionResult> Join(JoinViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _authService.RegisterParentAsync(model.Name, model.Email, model.Password);
            if (!result.Succeeded || result.Data == null)
            {
                ModelState.AddModelError(nameof(model.Email), result.ErrorMessage ?? "Registration failed.");
                return View(model);
            }

            await SignInParentAsync(result.Data);
            return RedirectToAction("Admin", "Parent");
        }

        [Route("/Login")]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginViewModel());
        }

        [Route("/Login")]
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            var parent = await _authService.AuthenticateParentAsync(model.Email, model.Password);
            if (parent == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            await SignInParentAsync(parent);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Admin", "Parent");
        }

        [Route("/ChildLogin")]
        [HttpGet]
        public IActionResult ChildLogin(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new ChildLoginViewModel());
        }

        [Route("/ChildLogin")]
        [HttpPost]
        public async Task<IActionResult> ChildLogin(ChildLoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            var child = await _authService.AuthenticateChildAsync(model.ParentEmail, model.ChildName, model.PIN);
            if (child == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid parent email, child name, or 4-digit PIN.");
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            await SignInChildAsync(child);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Me", "Child");
        }

        [Route("/Logout")]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("FinnyParentCookie");
            await HttpContext.SignOutAsync("FinnyChildCookie");
            return RedirectToAction(nameof(Home));
        }

        [Route("/SetLanguage")]
        [HttpPost]
        public IActionResult SetLanguage(string culture, string? returnUrl = null)
        {
            var normalizedCulture = culture == "ar" ? "ar" : "en";
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(normalizedCulture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    SameSite = SameSiteMode.Lax,
                    IsEssential = true
                });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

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
