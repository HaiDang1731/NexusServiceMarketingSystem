using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class InstallationController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Details(int id)
    {
        return View();
    }

    public IActionResult Complete(int id)
    {
        return View();
    }
}

