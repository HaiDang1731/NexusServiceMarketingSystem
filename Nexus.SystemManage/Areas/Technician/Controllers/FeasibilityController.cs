using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class FeasibilityController : Controller
{
    [HttpGet]
    public IActionResult FeasibilityList()
    {
        return RedirectToAction("Index", "Task", new
        {
            area = "Technician",
            taskType = TechnicianTaskType.FeasibilitySurvey
        });
    }

    [HttpGet]
    public IActionResult Details(int id)
    {
        return RedirectToAction("Details", "Task", new { area = "Technician", id });
    }

    [HttpGet]
    public IActionResult Check(int id)
    {
        return RedirectToAction("Details", "Task", new { area = "Technician", id });
    }
}