using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DeviceController : Controller
{
    private readonly NexusDbContext _context;

    public DeviceController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Device/DeviceList
    public async Task<IActionResult> DeviceList()
    {
        var devices = await _context.Equipment
            .Include(d => d.Vendor)
            .Include(d => d.Store)
            .OrderBy(d => d.Name)
            .ToListAsync();

        return View("~/Areas/Admin/Views/Components/Devices.cshtml", devices);
    }

    // GET: Admin/Device/DeviceCreate
    public async Task<IActionResult> DeviceCreate()
    {
        // Debug: Load all vendors first, then filter
        var allVendors = await _context.Vendors.ToListAsync();
        var activeVendors = allVendors.Where(v => v.IsActive).ToList();
        
        Console.WriteLine($"Total vendors: {allVendors.Count}");
        Console.WriteLine($"Active vendors: {activeVendors.Count}");
        
        // Use all vendors if no active vendors exist
        ViewBag.Vendors = activeVendors.Any() ? activeVendors : allVendors;
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        
        var device = new Equipment { IsActive = true };
        return View("~/Areas/Admin/Views/Components/DeviceForm.cshtml", device);
    }

    // POST: Admin/Device/DeviceCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeviceCreate([Bind("Name,SerialNumber,Type,Model,Description,Price,WarrantyPeriodMonths,VendorId,StoreId,IsActive")] Equipment device)
    {
        // Debug: Log raw form data
        Console.WriteLine("=== RAW FORM DATA ===");
        foreach (var key in Request.Form.Keys)
        {
            Console.WriteLine($"{key}: {Request.Form[key]}");
        }
        Console.WriteLine("===================");
        
        // Debug: Log all form values
        Console.WriteLine($"DeviceCreate POST - VendorId: {device.VendorId}");
        Console.WriteLine($"DeviceCreate POST - Type: {device.Type}");
        Console.WriteLine($"DeviceCreate POST - Name: {device.Name}");
        Console.WriteLine($"DeviceCreate POST - SerialNumber: {device.SerialNumber}");
        
        // Debug: Log ModelState errors
        if (!ModelState.IsValid)
        {
            Console.WriteLine("ModelState is NOT valid:");
            foreach (var key in ModelState.Keys)
            {
                var errors = ModelState[key].Errors;
                if (errors.Any())
                {
                    Console.WriteLine($"  {key}: {string.Join(", ", errors.Select(e => e.ErrorMessage))}");
                }
            }
            
            // Add specific error messages to TempData for debugging
            var errorMessages = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            TempData["ErrorMessage"] = "Có lỗi validation: " + string.Join(", ", errorMessages);
        }
        else
        {
            Console.WriteLine("ModelState is valid!");
        }

        if (ModelState.IsValid)
        {
            try
            {
                // Check if serial number already exists
                var existingDevice = await _context.Equipment.FirstOrDefaultAsync(d => d.SerialNumber == device.SerialNumber);
                if (existingDevice != null)
                {
                    ModelState.AddModelError("SerialNumber", "Số serial này đã tồn tại trong hệ thống.");
                    TempData["ErrorMessage"] = "Số serial này đã tồn tại trong hệ thống.";
                }
                else
                {
                    device.CreatedDate = DateTime.Now;
                    device.UpdatedDate = DateTime.Now;
                    
                    _context.Add(device);
                    await _context.SaveChangesAsync();
                    
                    TempData["SuccessMessage"] = "Thiết bị đã được tạo thành công!";
                    return RedirectToAction(nameof(DeviceList));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating device: {ex.Message}");
                TempData["ErrorMessage"] = $"Có lỗi xảy ra khi tạo thiết bị: {ex.Message}";
            }
        }
        
        // Use same logic as GET method
        var allVendors = await _context.Vendors.ToListAsync();
        var activeVendors = allVendors.Where(v => v.IsActive).ToList();
        ViewBag.Vendors = activeVendors.Any() ? activeVendors : allVendors;
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        return View("~/Areas/Admin/Views/Components/DeviceForm.cshtml", device);
    }

    // GET: Admin/Device/DeviceEdit/id
    public async Task<IActionResult> DeviceEdit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var device = await _context.Equipment.FindAsync(id);
        if (device == null)
        {
            return NotFound();
        }
        
        // Use same logic as GET method
        var allVendors = await _context.Vendors.ToListAsync();
        var activeVendors = allVendors.Where(v => v.IsActive).ToList();
        ViewBag.Vendors = activeVendors.Any() ? activeVendors : allVendors;
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        
        return View("~/Areas/Admin/Views/Components/DeviceForm.cshtml", device);
    }

    // POST: Admin/Device/DeviceEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeviceEdit(int id, [Bind("Id,Name,SerialNumber,Type,Model,Description,Price,WarrantyPeriodMonths,VendorId,StoreId,IsActive,CreatedDate")] Equipment device)
    {
        if (id != device.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                device.UpdatedDate = DateTime.Now;
                _context.Update(device);
                await _context.SaveChangesAsync();
                
                TempData["SuccessMessage"] = "Thiết bị đã được cập nhật thành công!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DeviceExists(device.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(DeviceList));
        }
        
        ViewBag.Vendors = await _context.Vendors.Where(v => v.IsActive).ToListAsync();
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        return View("~/Areas/Admin/Views/Components/DeviceForm.cshtml", device);
    }

    // POST: Admin/Device/DeviceDelete/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeviceDelete(int id)
    {
        var device = await _context.Equipment.FindAsync(id);
        if (device != null)
        {
            _context.Equipment.Remove(device);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Thiết bị đã được xóa thành công!";
        }

        return RedirectToAction(nameof(DeviceList));
    }

    private bool DeviceExists(int id)
    {
        return _context.Equipment.Any(e => e.Id == id);
    }

    private async Task LoadViewBagDataAsync()
    {
        // Load vendors - use all vendors if no active vendors exist
        var allVendors = await _context.Vendors.ToListAsync();
        var activeVendors = allVendors.Where(v => v.IsActive).ToList();
        ViewBag.Vendors = activeVendors.Any() ? activeVendors : allVendors;
        
        // Load stores
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
    }
}

