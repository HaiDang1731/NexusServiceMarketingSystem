using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class InstallationController : Controller
{
    private sealed record InstallationTask(int Id, string Customer, string Address, string Date, string Status, string Notes);

    private static readonly List<InstallationTask> _sampleTasks = new()
    {
        new InstallationTask(1, "Nguyễn Văn A", "123 Đường A, Quận B", "13/11/2025", "Chưa lắp đặt", ""),
        new InstallationTask(2, "Trần Thị B", "456 Đường C, Quận D", "14/11/2025", "Đang tiến hành", "Mang theo thiết bị A")
    };

    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.Tasks = _sampleTasks;
        return View();
    }

    [HttpGet]
    public IActionResult Details(int id)
    {
        var task = _sampleTasks.FirstOrDefault(t => t.Id == id);
        if (task == null) return NotFound();
        return View(task);
    }

    [HttpGet]
    public IActionResult Complete(int id)
    {
        var task = _sampleTasks.FirstOrDefault(t => t.Id == id);
        if (task == null) return NotFound();
        ViewBag.TaskId = id;
        return View(task); // pass model to view
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Complete(int id, string status, string? notes)
    {
        var idx = _sampleTasks.FindIndex(t => t.Id == id);
        if (idx == -1) return NotFound();

        var orig = _sampleTasks[idx];
        _sampleTasks[idx] = new InstallationTask(orig.Id, orig.Customer, orig.Address, orig.Date, status ?? orig.Status, notes ?? orig.Notes);

        TempData["SuccessMessage"] = $"Công việc #{id} đã được cập nhật.";
        return RedirectToAction(nameof(Index));
    }
}