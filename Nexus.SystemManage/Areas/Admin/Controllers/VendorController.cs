using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class VendorController : Controller
{
    private readonly NexusDbContext _context;

    public VendorController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Vendor/VendorList
    public async Task<IActionResult> VendorList()
    {
        var vendors = await _context.Vendors
            .OrderBy(v => v.Name)
            .ToListAsync();

        return View("~/Areas/Admin/Views/Components/Vendors.cshtml", vendors);
    }

    // GET: Admin/Vendor/VendorCreate
    public IActionResult VendorCreate()
    {
        var vendor = new Vendor { IsActive = true };
        return View("~/Areas/Admin/Views/Components/VendorForm.cshtml", vendor);
    }

    // POST: Admin/Vendor/VendorCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VendorCreate([Bind("Name,ContactPerson,Email,PhoneNumber,Address,IsActive")] Vendor vendor)
    {
        if (ModelState.IsValid)
        {
            vendor.CreatedDate = DateTime.Now;
            vendor.UpdatedDate = DateTime.Now;
            
            _context.Add(vendor);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Nhà cung cấp đã được tạo thành công!";
            return RedirectToAction(nameof(VendorList));
        }
        
        return View("~/Areas/Admin/Views/Components/VendorForm.cshtml", vendor);
    }

    // GET: Admin/Vendor/VendorEdit/id
    public async Task<IActionResult> VendorEdit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vendor = await _context.Vendors.FindAsync(id);
        if (vendor == null)
        {
            return NotFound();
        }
        
        return View("~/Areas/Admin/Views/Components/VendorForm.cshtml", vendor);
    }

    // POST: Admin/Vendor/VendorEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VendorEdit(int id, [Bind("Id,Name,ContactPerson,Email,PhoneNumber,Address,IsActive,CreatedDate")] Vendor vendor)
    {
        if (id != vendor.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                vendor.UpdatedDate = DateTime.Now;
                _context.Update(vendor);
                await _context.SaveChangesAsync();
                
                TempData["SuccessMessage"] = "Nhà cung cấp đã được cập nhật thành công!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!VendorExists(vendor.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(VendorList));
        }
        
        return View("~/Areas/Admin/Views/Components/VendorForm.cshtml", vendor);
    }

    

    // POST: Admin/Vendor/VendorDelete/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VendorDelete(int id)
    {
        var vendor = await _context.Vendors.FindAsync(id);
        if (vendor != null)
        {
            _context.Vendors.Remove(vendor);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Nhà cung cấp đã được xóa thành công!";
        }

        return RedirectToAction(nameof(VendorList));
    }



    private bool VendorExists(int id)
    {
        return _context.Vendors.Any(e => e.Id == id);
    }

}

