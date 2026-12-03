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
        [Authorize(AuthenticationSchemes = "ParentCookie")]
        public async Task<IActionResult> Dashboard(DashboardViewModel model, int childId)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = await HttpContext.AuthenticateAsync("ParentCookie");
            var children = await _parentService.GetParentChildren(userId.Principal?.FindFirst(ClaimTypes.Name)?.Value ?? "0");

            model.GetChildren.Children = children;
            model.GetGoals.Goals = await _parentService.GetGoals(childId);

            model.GetChildGoalProgress.ChildId = childId;
            return View(model);
        }

        [HttpGet("/signup")]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost("/signup")]
        public async Task<IActionResult> SignUp(ParentSignUpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var parent = await _parentService.SignUp(model.Name, model.Email, model.Password);
            if (parent != null)
            {
                var claims = new List<Claim>
                    {
                        new(ClaimTypes.Name, parent.ID.ToString()),
                        new(ClaimTypes.Email, parent.Email)
                    };

                var identity = new ClaimsIdentity(claims, "ParentCookie");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };
                var principal = new ClaimsPrincipal(identity);
                await HttpContext.SignInAsync("ParentCookie", principal, authProperties);
                return RedirectToAction("Dashboard", "Parent");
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
            var parent = await _parentService.Login(model.Email, model.Password);
            if (parent != null)
            {
                var claims = new List<Claim>
                    {
                        new(ClaimTypes.Name, parent.ID.ToString()),
                        new(ClaimTypes.Email, parent.Email)
                    };

                var identity = new ClaimsIdentity(claims, "ParentCookie");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };
                var principal = new ClaimsPrincipal(identity);
                await HttpContext.SignInAsync("ParentCookie", principal, authProperties);
                return RedirectToAction("Dashboard", "Parent");
            }
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        public async Task<IActionResult> CreateChild(DashboardViewModel model)
        {
            var userId = await HttpContext.AuthenticateAsync("ParentCookie");
            var parent = await _parentService.GetParentById(int.Parse(userId.Principal?.FindFirst(ClaimTypes.Name)?.Value ?? "0"));
            if (parent != null)
            {
                await _parentService.CreateChild(model.CreateChild.Name, model.CreateChild.PIN, parent);
            }
            
            return RedirectToAction("Dashboard", "Parent");
        }

        public async Task<IActionResult> CreateTask(DashboardViewModel model)
        {
            var userId = await HttpContext.AuthenticateAsync("ParentCookie");
            var parent = await _parentService.GetParentById(int.Parse(userId.Principal?.FindFirst(ClaimTypes.Name)?.Value ?? "0"));
            if (parent != null)
            {
                await _parentService.CreateTask(model.CreateTask.Title, model.CreateTask.Description, parent);
            }
            return RedirectToAction("Dashboard", "Parent");
        }

        public async Task<IActionResult> CreateGoal(DashboardViewModel model, List<string> childIds)
        {
            var userId = await HttpContext.AuthenticateAsync("ParentCookie");
            var parent = await _parentService.GetParentById(int.Parse(userId.Principal?.FindFirst(ClaimTypes.Name)?.Value ?? "0"));
            if (parent != null)
            {
                var createdGoal = await _parentService.CreateGoal(model.CreateGoal.Title, model.CreateGoal.Target, parent);
                
                foreach (var id in childIds)
                {
                    if (int.TryParse(id, out int childId))
                    {
                        var child = await _context.ChildTable.FirstOrDefaultAsync(c => c.ID == childId);
                        if (child != null)
                        {
                            _context.ChildGoalProgressTable.Add(new ChildGoalProgress { Child = child, Goal = createdGoal });
                            await _context.SaveChangesAsync();
                        }
                    }
                }
            }
            return RedirectToAction("Dashboard", "Parent");
        }

        public async Task<IActionResult> GetInfo()
        {
            return RedirectToAction("Dashboard", "Parent");
        }
    }
}
