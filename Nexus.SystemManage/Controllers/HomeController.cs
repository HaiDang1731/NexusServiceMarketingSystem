using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        // Redirect to login by default
        return RedirectToAction("Login", "Auth");
    }
}

