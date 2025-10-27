using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.Accountant.Controllers;

[Area("Accountant")]
[Authorize(Roles = "Accountant")]
public class ReportController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Revenue()
    {
        return View();
    }

    public IActionResult Expense()
    {
        return View();
    }

    public IActionResult Profit()
    {
        return View();
    }
}

