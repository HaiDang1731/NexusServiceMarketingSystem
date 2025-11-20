using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;
using Nexus.SystemManage.Areas.Technician.ViewModels;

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

        var profile = await _context.TechnicianProfiles
            .Include(tp => tp.PrimaryStore)
            .Include(tp => tp.User)
            .FirstOrDefaultAsync(tp => tp.UserId == userId);
        
        if (profile == null)
        {
            TempData["ErrorMessage"] = "Tài khoản kỹ thuật chưa được gán hồ sơ. Vui lòng liên hệ quản trị viên.";
            return View("~/Areas/Technician/Views/Components/TechnicianProfileRequired.cshtml");
        }

        var baseQuery = _context.TechnicianTasks
            .Include(t => t.Order)
                .ThenInclude(o => o.Customer)
            .Include(t => t.Order)
                .ThenInclude(o => o.Plans)
            .Include(t => t.Order)
                .ThenInclude(o => o.Store)
            .Where(t => t.TechnicianProfileId == profile.Id);

        // Thống kê tổng quan
        var totalTasks = await baseQuery.CountAsync();
        var pendingTasks = await baseQuery.CountAsync(t => t.Status == TechnicianTaskStatus.Pending);
        var scheduledTasks = await baseQuery.CountAsync(t => t.Status == TechnicianTaskStatus.Scheduled);
        var inProgressTasks = await baseQuery.CountAsync(t => t.Status == TechnicianTaskStatus.InProgress);
        var completedTasks = await baseQuery.CountAsync(t => t.Status == TechnicianTaskStatus.Completed);
        var failedTasks = await baseQuery.CountAsync(t => t.Status == TechnicianTaskStatus.Failed);
        var cancelledTasks = await baseQuery.CountAsync(t => t.Status == TechnicianTaskStatus.Cancelled);

        // Thống kê theo loại
        var feasibilityTasks = await baseQuery.CountAsync(t => t.TaskType == TechnicianTaskType.FeasibilitySurvey && t.Status != TechnicianTaskStatus.Completed);
        var installationTasks = await baseQuery.CountAsync(t => t.TaskType == TechnicianTaskType.Installation && t.Status != TechnicianTaskStatus.Completed);
        var activeConnections = await _context.Connections.CountAsync(c => c.UserId == userId && c.Status == ConnectionStatus.Active);

        // Công việc gần đây
        var recentTasks = await baseQuery
            .OrderByDescending(t => t.UpdatedDate)
            .Take(10)
            .ToListAsync();

        // Công việc cần xử lý gấp (Pending, Scheduled, InProgress - sắp xếp theo priority và scheduled time)
        var urgentTasks = await baseQuery
            .Where(t => t.Status == TechnicianTaskStatus.Pending || 
                       t.Status == TechnicianTaskStatus.Scheduled || 
                       t.Status == TechnicianTaskStatus.InProgress)
            .OrderBy(t => t.Priority == TechnicianTaskPriority.High ? 0 : 
                         t.Priority == TechnicianTaskPriority.Normal ? 1 : 2)
            .ThenBy(t => t.ScheduledStart)
            .Take(5)
            .ToListAsync();

        // Kết nối gần đây
        var recentConnections = await _context.Connections
            .Include(c => c.Order)
                .ThenInclude(o => o.Customer)
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedDate)
            .Take(5)
            .ToListAsync();

        var viewModel = new TechnicianDashboardViewModel
        {
            TotalTasks = totalTasks,
            PendingTasks = pendingTasks,
            ScheduledTasks = scheduledTasks,
            InProgressTasks = inProgressTasks,
            CompletedTasks = completedTasks,
            FailedTasks = failedTasks,
            CancelledTasks = cancelledTasks,
            FeasibilityTasks = feasibilityTasks,
            InstallationTasks = installationTasks,
            ActiveConnections = activeConnections,
            RecentTasks = recentTasks,
            UrgentTasks = urgentTasks,
            RecentConnections = recentConnections,
            Profile = profile,
            PrimaryStore = profile.PrimaryStore
        };

        return View("~/Areas/Technician/Views/Components/Dashboard.cshtml", viewModel);
    }
}

