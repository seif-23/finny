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
        [HttpGet("/")]
        public IActionResult Home()
        {
            return View();
        }
    }
}
