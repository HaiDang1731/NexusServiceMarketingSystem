using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ServiceController : Controller
{
    private readonly NexusDbContext _context;

    public ServiceController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Service/ServiceList
    public async Task<IActionResult> ServiceList()
    {
        var services = await _context.Services
            .OrderBy(s => s.Category)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return View("~/Areas/Admin/Views/Components/Services.cshtml", services);
    }

    // GET: Admin/Service/ServiceCreate
    public IActionResult ServiceCreate()
    {
        var service = new Service { IsActive = true };
        return View("~/Areas/Admin/Views/Components/ServiceForm.cshtml", service);
    }

    // POST: Admin/Service/ServiceCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ServiceCreate([Bind("Name,Category,Description,IsActive")] Service service)
    {
        if (ModelState.IsValid)
        {
            service.CreatedDate = DateTime.Now;
            service.UpdatedDate = DateTime.Now;
            
            _context.Add(service);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Service category has been created successfully!";
            return RedirectToAction(nameof(ServiceList));
        }
        
        return View("~/Areas/Admin/Views/Components/ServiceForm.cshtml", service);
    }

    // GET: Admin/Service/ServiceEdit/id
    public async Task<IActionResult> ServiceEdit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var service = await _context.Services.FindAsync(id);
        if (service == null)
        {
            return NotFound();
        }
        
        return View("~/Areas/Admin/Views/Components/ServiceForm.cshtml", service);
    }

    // POST: Admin/Service/ServiceEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ServiceEdit(int id, [Bind("Id,Name,Category,Description,IsActive,CreatedDate")] Service service)
    {
        if (id != service.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                service.UpdatedDate = DateTime.Now;
                _context.Update(service);
                await _context.SaveChangesAsync();
                
                TempData["SuccessMessage"] = "Service category has been updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ServiceExists(service.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(ServiceList));
        }
        
        return View("~/Areas/Admin/Views/Components/ServiceForm.cshtml", service);
    }

    // POST: Admin/Service/ServiceDelete/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ServiceDelete(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service != null)
        {
            // Check if service has plans
            var hasPlans = await _context.Plans.AnyAsync(p => p.ServiceId == id);
            if (hasPlans)
            {
                TempData["ErrorMessage"] = "Cannot delete this service category because there are linked service plans!";
                return RedirectToAction(nameof(ServiceList));
            }
            
            _context.Services.Remove(service);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Service category has been deleted successfully!";
        }

        return RedirectToAction(nameof(ServiceList));
    }

    private bool ServiceExists(int id)
    {
        return _context.Services.Any(e => e.Id == id);
    }
}

