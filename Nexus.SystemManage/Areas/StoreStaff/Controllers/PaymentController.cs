using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class PaymentController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Process(int orderId)
    {
        return View();
    }

    public IActionResult Receipt(int id)
    {
        return View();
    }
}

