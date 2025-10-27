using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class FeasibilityController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Check(int id)
    {
        return View();
    }

    public IActionResult Approve(int id)
    {
        return View();
    }
}

