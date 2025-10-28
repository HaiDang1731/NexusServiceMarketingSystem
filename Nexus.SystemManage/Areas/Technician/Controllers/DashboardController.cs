using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View("~/Areas/Technician/Views/Components/Dashboard.cshtml");
    }
}

