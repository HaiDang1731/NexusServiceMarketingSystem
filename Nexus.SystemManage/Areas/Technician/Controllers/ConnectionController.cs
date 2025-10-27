using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class ConnectionController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Manage(int id)
    {
        return View();
    }

    public IActionResult Test(int id)
    {
        return View();
    }
}

