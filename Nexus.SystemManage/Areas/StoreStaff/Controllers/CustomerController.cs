using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class CustomerController : Controller
{
    public IActionResult CustomerList()
    {
        return View("~/Areas/StoreStaff/Views/Components/Customers.cshtml");
    }

    public IActionResult Details()
    {
        return View();
    }

    public IActionResult Create()
    {
        return View();
    }
}

