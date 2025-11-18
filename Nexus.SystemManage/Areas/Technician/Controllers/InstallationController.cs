using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class InstallationController : Controller
{
    [HttpGet]
    public IActionResult InstallationList()
    {
        return RedirectToAction("Index", "Task", new
        {
            area = "Technician",
            taskType = TechnicianTaskType.Installation
        });
    }
}