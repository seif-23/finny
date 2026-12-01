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

namespace FinnyApp.Web.Controllers
{
    public class ParentController : Controller
    {
        private readonly DataContext _context;
        private readonly IPasswordHasher<Parent> _hasher;

        public ParentController(DataContext context, IPasswordHasher<Parent> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        [HttpGet("/login")]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost("/login")]
        public async Task<IActionResult> Login(UserLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.ParentTable.FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user != null)
            {
                var result = _hasher.VerifyHashedPassword(user, user.Password, model.Password);
                if (result != PasswordVerificationResult.Failed)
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
            }
            ModelState.AddModelError(string.Empty, "No User Found!");
            return View();
        }

        [HttpGet("/signup")]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost("/signup")]
        public IActionResult SignUp(UserSignUpViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (_context.ParentTable.Any(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "الإيميل مستخدم بالفعل");
                return View(model);
            }

            var user = new Parent { Name = model.Name, Email = model.Email, Password = string.Empty };
            user.Password = _hasher.HashPassword(user, model.Password);

            _context.ParentTable.Add(user);
            _context.SaveChanges();
            return Content("Sign up successful");
        }

        [Authorize(AuthenticationSchemes = "FinnyUserCookie")]
        [HttpGet("/dashboard")]
        public IActionResult Dashboard()
        {
            return View();
        }

        [Authorize(AuthenticationSchemes = "FinnyUserCookie")]
        [HttpPost]
        public async Task<IActionResult> CreateSubUser(DashboardViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = await HttpContext.AuthenticateAsync("FinnyUserCookie");

                if (userId.Succeeded)
                {
                    var ID = userId.Principal?.FindFirst(ClaimTypes.Name)?.Value;
                    var user = _context.ParentTable.FirstOrDefault(u => u.ID.ToString() == ID);
                    var subUser = new Child
                    {
                        User = user,
                        Name = model.CreateSubUser.Name,
                        PIN = model.CreateSubUser.PIN,
                    };
                    _context.ChildTable.Add(subUser);
                    _context.SaveChanges();
                    return Content("SubUser created successfully");
                }
            }
            return View(model);
        }

        [Authorize(AuthenticationSchemes = "FinnyUserCookie")]
        [HttpPost]
        public async Task<IActionResult> CreateSubUserTask(DashboardViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = await HttpContext.AuthenticateAsync("FinnyUserCookie");

                if (userId.Succeeded)
                {
                    var ID = userId.Principal?.FindFirst(ClaimTypes.Name)?.Value;
                    var user = _context.ParentTable.FirstOrDefault(u => u.ID.ToString() == ID);
                    var task = new DAL.Database.Entities.Task
                    {
                        User = user,
                        Title = model.CreateTask.Title,
                        Description = model.CreateTask.Description,
                    };
                    _context.TaskTable.Add(task);
                    _context.SaveChanges();
                    return Content("Task created successfully");
                }
            }
            return View(model);
        }

        [Authorize(AuthenticationSchemes = "FinnyUserCookie")]
        [HttpPost]
        public async Task<IActionResult> CreateSubUserGoal(DashboardViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = await HttpContext.AuthenticateAsync("FinnyUserCookie");

                if (userId.Succeeded)
                {
                    var ID = userId.Principal?.FindFirst(ClaimTypes.Name)?.Value;
                    var user = _context.ParentTable.FirstOrDefault(u => u.ID.ToString() == ID);
                    var goal = new DAL.Database.Entities.Goal
                    {
                        User = user,
                        Title = model.CreateGoal.Title
                    };
                    _context.GoalTable.Add(goal);
                    _context.SaveChanges();
                    return Content("Goal created successfully");
                }
            }
            return View(model);
        }
    }
}
