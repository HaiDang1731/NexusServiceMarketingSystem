using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class OrderController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Create()
    {
        return View();
    }

    public IActionResult Details(int id)
    {
        return View();
    }

    public IActionResult Process(int id)
    {
        return View();
    }
}

