using Microsoft.AspNetCore.Mvc;

namespace FinnyApp.Web.Controllers;

public class GlobalController : Controller
{
    [HttpGet("/")]
    public IActionResult Home()
    {
        return View();
    }

    [HttpGet("/Error")]
    public IActionResult Error()
    {
        return View("Error");
    }
}
