using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.Accountant.Controllers;

[Area("Accountant")]
[Authorize(Roles = "Accountant")]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View("~/Areas/Accountant/Views/Components/Index.cshtml");
    }
}

