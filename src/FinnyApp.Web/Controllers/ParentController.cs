using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Components.Authorization;
using FinnyApp.BLL.Services;

namespace FinnyApp.Web.Controllers
{
    public class ParentController : Controller
    {
        private readonly DataContext _context;
        private readonly IPasswordHasher<Parent> _hasher;
        private readonly ParentService _parentService;

        public ParentController(DataContext context, IPasswordHasher<Parent> hasher, ParentService parentService)
        {
            _context = context;
            _hasher = hasher;
            _parentService = parentService;
        }

        [HttpGet("/dashboard")]
        [Authorize(AuthenticationSchemes = "FinnyUserCookie")]
        public IActionResult Dashboard()
        {
            return View();
        }

        [HttpGet("/signup")]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost("/signup")]
        public async Task<IActionResult> SignUp(ParentSignUpViewModel model)
        {
            if (ModelState.IsValid)
            {
                await _parentService.CreateParent(model.Name, model.Email, model.Password);
                return Content("Sign up successful");
            }
            return View(model);
        }

        [HttpGet("/login")]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost("/login")]
        public async Task<IActionResult> Login(ParentLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var user = await _parentService.Login(model.Email, model.Password);
            if (user != null)
            {
                var claims = new List<Claim>
                    {
                        new(ClaimTypes.Name, user.ID.ToString()),
                        new(ClaimTypes.Email, user.Email)
                    };

                var identity = new ClaimsIdentity(claims, "FinnyUserCookie");
                var principal = new ClaimsPrincipal(identity);
                await HttpContext.SignInAsync("FinnyUserCookie", principal);
                return Content("Login successful");
            }
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        public async Task<IActionResult> CreateChild(DashboardViewModel model)
        {
            var userId = await HttpContext.AuthenticateAsync("FinnyUserCookie");
            var parent = await _parentService.GetParentById(int.Parse(userId.Principal?.FindFirst(ClaimTypes.Name)?.Value ?? "0"));
            if (parent != null)
            {
                await _parentService.CreateChild(model.CreateChild.Name, model.CreateChild.PIN, parent);
            }
            
            return Content("Child created successfully");
        }

        public async Task<IActionResult> CreateTask(DashboardViewModel model)
        {
            var userId = await HttpContext.AuthenticateAsync("FinnyUserCookie");
            var parent = await _parentService.GetParentById(int.Parse(userId.Principal?.FindFirst(ClaimTypes.Name)?.Value ?? "0"));
            if (parent != null)
            {
                await _parentService.CreateTask(model.CreateTask.Title, model.CreateTask.Description, parent);
            }
            return Content("Task created successfully");
        }
    }
}
