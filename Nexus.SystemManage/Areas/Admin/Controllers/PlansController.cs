using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PlansController : Controller
{
    private readonly NexusDbContext _context;

    public PlansController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Plans/PlansList
    public async Task<IActionResult> PlansList()
    {
        var plans = await _context.Plans
            .Include(p => p.Service)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View("~/Areas/Admin/Views/Components/Plans.cshtml", plans);
    }

    // GET: Admin/Plans/PlansCreate
    public async Task<IActionResult> PlansCreate()
    {
        ViewBag.Services = await _context.Services.Where(s => s.IsActive).ToListAsync();
        
        var plan = new Plans { IsActive = true };
        return View("~/Areas/Admin/Views/Components/PlansForm.cshtml", plan);
    }

    // POST: Admin/Plans/PlansCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlansCreate([Bind("Name,Type,Speed,Description,Price,DurationMonths,HoursLimit,SecurityDeposit,ServiceId,IsActive")] Plans plan)
    {
        // Remove navigation property validation errors
        ModelState.Remove("Service");
        
        if (ModelState.IsValid)
        {
            plan.CreatedDate = DateTime.Now;
            plan.UpdatedDate = DateTime.Now;
            
            _context.Add(plan);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Service plan has been created successfully!";
            return RedirectToAction(nameof(PlansList));
        }
        
        ViewBag.Services = await _context.Services.Where(s => s.IsActive).ToListAsync();
        return View("~/Areas/Admin/Views/Components/PlansForm.cshtml", plan);
    }

    // GET: Admin/Plans/PlansEdit/id
    public async Task<IActionResult> PlansEdit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var plan = await _context.Plans.FindAsync(id);
        if (plan == null)
        {
            return NotFound();
        }
        
        ViewBag.Services = await _context.Services.Where(s => s.IsActive).ToListAsync();
        
        return View("~/Areas/Admin/Views/Components/PlansForm.cshtml", plan);
    }

    // POST: Admin/Plans/PlansEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlansEdit(int id, [Bind("Id,Name,Type,Speed,Description,Price,DurationMonths,HoursLimit,SecurityDeposit,ServiceId,IsActive,CreatedDate")] Plans plan)
    {
        if (id != plan.Id)
        {
            return NotFound();
        }

        // Remove navigation property validation errors
        ModelState.Remove("Service");
        
        if (ModelState.IsValid)
        {
            try
            {
                plan.UpdatedDate = DateTime.Now;
                _context.Update(plan);
                await _context.SaveChangesAsync();
                
                TempData["SuccessMessage"] = "Service plan has been updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PlanExists(plan.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(PlansList));
        }
        
        ViewBag.Services = await _context.Services.Where(s => s.IsActive).ToListAsync();
        return View("~/Areas/Admin/Views/Components/PlansForm.cshtml", plan);
    }

    // POST: Admin/Plans/PlansDelete/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlansDelete(int id)
    {
        var plan = await _context.Plans.FindAsync(id);
        if (plan != null)
        {
            _context.Plans.Remove(plan);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Service plan has been deleted successfully!";
        }

        return RedirectToAction(nameof(PlansList));
    }

    private bool PlanExists(int id)
    {
        return _context.Plans.Any(e => e.Id == id);
    }
}
