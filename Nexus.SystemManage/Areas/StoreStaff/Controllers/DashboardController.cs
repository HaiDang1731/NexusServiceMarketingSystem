using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View("~/Areas/StoreStaff/Views/Components/Dashboard.cshtml");
    }
}

