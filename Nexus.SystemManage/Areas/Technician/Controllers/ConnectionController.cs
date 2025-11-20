using System;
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
public class ConnectionController : Controller
{
    private readonly NexusDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ConnectionController(NexusDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(ConnectionStatus? status, string? search)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Auth", new { area = "" });
        }

        var query = _context.Connections
            .Include(c => c.Order)
                .ThenInclude(o => o.Customer)
            .Where(c => c.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(c =>
                c.ServiceName.ToLower().Contains(keyword) ||
                c.ConnectionId.ToLower().Contains(keyword));
        }

        var list = await query
            .OrderByDescending(c => c.UpdatedDate)
            .ToListAsync();

        ViewBag.Status = status;
        ViewBag.Search = search;

        return View("~/Areas/Technician/Views/Components/Connection.cshtml", list);
    }

    [HttpGet]
    public async Task<IActionResult> ConnectionList(ConnectionStatus? status, string? search)
    {
        return await Index(status, search);
    }

    [HttpGet]
    public async Task<IActionResult> Manage(int id)
    {
        var connection = await GetConnectionForCurrentTechnicianAsync(id);
        if (connection == null)
        {
            return NotFound();
        }

        return View("~/Areas/Technician/Views/Components/ConnectionManage.cshtml", connection);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(int id, [Bind("Id,ServiceName,ServiceType,ConnectionId,Username,Password,PhoneNumber,MonthlyFee,Status,StartDate,EndDate,SuspensionDate,Notes")] Connections form)
    {
        var connection = await GetConnectionForCurrentTechnicianAsync(id);
        if (connection == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            connection.ServiceName = form.ServiceName;
            connection.ServiceType = form.ServiceType;
            connection.ConnectionId = form.ConnectionId;
            connection.Username = form.Username;
            connection.Password = form.Password;
            connection.PhoneNumber = form.PhoneNumber;
            connection.MonthlyFee = form.MonthlyFee;
            connection.Status = form.Status;
            connection.StartDate = form.StartDate;
            connection.EndDate = form.EndDate;
            connection.SuspensionDate = form.SuspensionDate;
            connection.Notes = form.Notes;
            connection.UpdatedDate = DateTime.Now;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã cập nhật kết nối.";
            return RedirectToAction(nameof(Index));
        }

        return View("~/Areas/Technician/Views/Components/ConnectionManage.cshtml", connection);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, ConnectionStatus status)
    {
        var connection = await GetConnectionForCurrentTechnicianAsync(id);
        if (connection == null)
        {
            return NotFound();
        }

        connection.Status = status;
        connection.UpdatedDate = DateTime.Now;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Connection #{connection.ConnectionId} status has been updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Test(int id)
    {
        var connection = await GetConnectionForCurrentTechnicianAsync(id);
        if (connection == null)
        {
            return NotFound();
        }

        return View("~/Areas/Technician/Views/Components/ConnectionTest.cshtml", connection);
    }

    private async Task<Connections?> GetConnectionForCurrentTechnicianAsync(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _context.Connections
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
    }
}

