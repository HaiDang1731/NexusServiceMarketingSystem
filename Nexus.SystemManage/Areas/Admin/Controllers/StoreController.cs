using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class StoreController : Controller
{
    private readonly NexusDbContext _context;

    public StoreController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Store/StoreList
    public async Task<IActionResult> StoreList()
    {
        var stores = await _context.Stores
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View("~/Areas/Admin/Views/Components/Stores.cshtml", stores);
    }

    // GET: Admin/Store/StoreCreate
    public IActionResult StoreCreate()
    {
        var store = new Store { IsActive = true };
        return View("~/Areas/Admin/Views/Components/StoreForm.cshtml", store);
    }

    // POST: Admin/Store/StoreCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StoreCreate([Bind("Name,Address,PhoneNumber,Email,ManagerName,CityCode,IsActive")] Store store)
    {
        if (ModelState.IsValid)
        {
            store.CreatedDate = DateTime.Now;
            store.UpdatedDate = DateTime.Now;
            
            _context.Add(store);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Store has been created successfully!";
            return RedirectToAction(nameof(StoreList));
        }
        
        return View("~/Areas/Admin/Views/Components/StoreForm.cshtml", store);
    }

    // GET: Admin/Store/StoreEdit/id
    public async Task<IActionResult> StoreEdit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var store = await _context.Stores.FindAsync(id);
        if (store == null)
        {
            return NotFound();
        }
        
        return View("~/Areas/Admin/Views/Components/StoreForm.cshtml", store);
    }

    // POST: Admin/Store/StoreEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StoreEdit(int id, [Bind("Id,Name,Address,PhoneNumber,Email,ManagerName,CityCode,IsActive,CreatedDate")] Store store)
    {
        if (id != store.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                store.UpdatedDate = DateTime.Now;
                _context.Update(store);
                await _context.SaveChangesAsync();
                
                TempData["SuccessMessage"] = "Store has been updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!StoreExists(store.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(StoreList));
        }
        
        return View("~/Areas/Admin/Views/Components/StoreForm.cshtml", store);
    }

    // POST: Admin/Store/StoreDelete/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StoreDelete(int id)
    {
        var store = await _context.Stores.FindAsync(id);
        if (store != null)
        {
            _context.Stores.Remove(store);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Store has been deleted successfully!";
        }

        return RedirectToAction(nameof(StoreList));
    }

    private bool StoreExists(int id)
    {
        return _context.Stores.Any(e => e.Id == id);
    }
}

