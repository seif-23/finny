using Microsoft.AspNetCore.Mvc;
using FinnyApp.Web.ViewModels.Auth;
using FinnyApp.BLL.Services;

namespace FinnyApp.Web.Controllers
{
    public class AuthController : Controller
    {
        private readonly AuthService _authService;
        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        // GET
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

        // POST
        [HttpPost("parent/join")]
        public async Task<IActionResult> ParentJoin(ParentJoinViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            await _authService.ParentJoin(model.Name, model.Email, model.Password);
            return Content("Parent joined successfully.");
        }

        [HttpPost("parent/login")]
        public async Task<IActionResult> ParentLogin(ParentLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            await _authService.ParentLogin(model.Email, model.Password);
            return Content("Parent logged in successfully.");
        }

        [HttpPost("child/login")]
        public async Task<IActionResult> ChildLogin(ChildLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            await _authService.ChildLogin(model.ParentEmail, model.PIN);
            return Content("Child logged in successfully.");
        }
    }
}
