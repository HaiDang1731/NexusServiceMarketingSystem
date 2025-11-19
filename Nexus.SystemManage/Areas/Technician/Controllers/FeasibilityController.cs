using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class FeasibilityController : Controller
{
    // GET: Technician/Feasibility
    public IActionResult Index()
    {
        // Optionally populate ViewBag.Tasks from your repository/DB.
        // ViewBag.Tasks = repo.GetPendingFeasibility();
        return View();
    }

    // GET: Technician/Feasibility/Check/5
    public IActionResult Check(int id)
    {
        // Optionally load a task model and pass to the view:
        // var model = repo.GetById(id);
        // return View(model);
        ViewBag.TaskId = id;
        return View();
    }

    // POST: Technician/Feasibility/Check/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Check(int id, string infrastructure, string notes)
    {
        // TODO: save infrastructure & notes to DB/repository
        TempData["SuccessMessage"] = $"Kiểm tra #{id} đã được lưu.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Technician/Feasibility/Approve/5
    public IActionResult Approve(int id)
    {
        // Optionally load a model for review/approval
        ViewBag.TaskId = id;
        return View();
    }

    // POST: Technician/Feasibility/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Approve(int id, string status, string approvalNotes)
    {
        // TODO: update task status in DB/repository
        TempData["SuccessMessage"] = $"Khảo sát #{id} cập nhật trạng thái: {status}";
        return RedirectToAction(nameof(Index));
    }
}