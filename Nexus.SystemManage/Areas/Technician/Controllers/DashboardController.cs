using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class DashboardController : Controller
{
    private readonly NexusDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(NexusDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Auth", new { area = "" });
        }

        var profile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.UserId == userId);
        if (profile == null)
        {
            TempData["ErrorMessage"] = "Tài khoản kỹ thuật chưa được gán hồ sơ. Vui lòng liên hệ quản trị viên.";
            return View("~/Areas/Technician/Views/Components/TechnicianProfileRequired.cshtml");
        }

        var baseQuery = _context.TechnicianTasks
            .Include(t => t.Order)
                .ThenInclude(o => o.Customer)
            .Where(t => t.TechnicianProfileId == profile.Id);

        ViewBag.FeasibilityCount = await baseQuery.CountAsync(t => t.TaskType == TechnicianTaskType.FeasibilitySurvey && t.Status != TechnicianTaskStatus.Completed);
        ViewBag.InstallationCount = await baseQuery.CountAsync(t => t.TaskType == TechnicianTaskType.Installation && t.Status != TechnicianTaskStatus.Completed);
        ViewBag.ConnectionCount = await _context.Connections.CountAsync(c => c.UserId == userId && c.Status == ConnectionStatus.Pending);

        var recentTasks = await baseQuery
            .OrderByDescending(t => t.UpdatedDate)
            .Take(5)
            .Select(t => new
            {
                t.Id,
                Customer = t.Order.Customer.FullName,
                Address = t.Location,
                RequestDate = t.ScheduledStart.ToString("dd/MM/yyyy HH:mm"),
                Status = t.Status.ToString()
            })
            .ToListAsync();

        ViewBag.Tasks = recentTasks;

        return View("~/Areas/Technician/Views/Components/Dashboard.cshtml");
    }
}

