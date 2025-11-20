using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class EquipmentController : Controller
{
    private readonly NexusDbContext _context;

    public EquipmentController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Equipment/EquipmentList
    public async Task<IActionResult> EquipmentList(int? storeId, EquipmentStatus? status)
    {
        var query = _context.Equipment
            .Include(d => d.Vendor)
            .Include(d => d.Store)
            .AsQueryable();

        // Filter by store
        if (storeId.HasValue)
        {
            query = query.Where(d => d.StoreId == storeId.Value);
        }

        // Filter by status
        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        var devices = await query.OrderBy(d => d.Name).ToListAsync();

        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        ViewBag.SelectedStoreId = storeId;
        ViewBag.SelectedStatus = status;

        return View("~/Areas/Admin/Views/Components/Equipment.cshtml", devices);
    }

    // GET: Admin/Equipment/EquipmentCreate
    public async Task<IActionResult> EquipmentCreate()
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
        return View("~/Areas/Admin/Views/Components/EquipmentForm.cshtml", device);
    }

    // POST: Admin/Equipment/EquipmentCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EquipmentCreate([Bind("Name,SerialNumber,Type,Model,Description,Price,WarrantyPeriodMonths,VendorId,StoreId,IsActive")] Equipment device)
    {
        // Debug: Log raw form data
        Console.WriteLine("=== RAW FORM DATA ===");
        foreach (var key in Request.Form.Keys)
        {
            Console.WriteLine($"{key}: {Request.Form[key]}");
        }
        Console.WriteLine("===================");
        
        // Debug: Log all form values
        Console.WriteLine($"EquipmentCreate POST - VendorId: {device.VendorId}");
        Console.WriteLine($"EquipmentCreate POST - Type: {device.Type}");
        Console.WriteLine($"EquipmentCreate POST - Name: {device.Name}");
        Console.WriteLine($"EquipmentCreate POST - SerialNumber: {device.SerialNumber}");
        
        // Remove navigation property validation errors
        ModelState.Remove("Vendor");
        ModelState.Remove("Store");
        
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
            TempData["ErrorMessage"] = "Validation error: " + string.Join(", ", errorMessages);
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
                    ModelState.AddModelError("SerialNumber", "This serial number already exists in the system.");
                    TempData["ErrorMessage"] = "This serial number already exists in the system.";
                }
                else
                {
                    device.CreatedDate = DateTime.Now;
                    device.UpdatedDate = DateTime.Now;
                    device.Status = EquipmentStatus.InStock; // Default is in stock
                    
                    _context.Add(device);
                    await _context.SaveChangesAsync();
                    
                    TempData["SuccessMessage"] = "Equipment has been created successfully!";
                    return RedirectToAction(nameof(EquipmentList));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating device: {ex.Message}");
                TempData["ErrorMessage"] = $"An error occurred while creating equipment: {ex.Message}";
            }
        }
        
        // Use same logic as GET method
        var allVendors = await _context.Vendors.ToListAsync();
        var activeVendors = allVendors.Where(v => v.IsActive).ToList();
        ViewBag.Vendors = activeVendors.Any() ? activeVendors : allVendors;
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        return View("~/Areas/Admin/Views/Components/EquipmentForm.cshtml", device);
    }

    // GET: Admin/Equipment/EquipmentEdit/id
    public async Task<IActionResult> EquipmentEdit(int? id)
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
        
        return View("~/Areas/Admin/Views/Components/EquipmentForm.cshtml", device);
    }

    // POST: Admin/Equipment/EquipmentEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EquipmentEdit(int id, [Bind("Id,Name,SerialNumber,Type,Model,Description,Price,WarrantyPeriodMonths,Status,VendorId,StoreId,IsActive,CreatedDate")] Equipment device)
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
                
                TempData["SuccessMessage"] = "Equipment has been updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EquipmentExists(device.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(EquipmentList));
        }
        
        ViewBag.Vendors = await _context.Vendors.Where(v => v.IsActive).ToListAsync();
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        return View("~/Areas/Admin/Views/Components/EquipmentForm.cshtml", device);
    }

    // POST: Admin/Equipment/EquipmentDelete/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EquipmentDelete(int id)
    {
        var device = await _context.Equipment.FindAsync(id);
        if (device != null)
        {
            _context.Equipment.Remove(device);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Equipment has been deleted successfully!";
        }

        return RedirectToAction(nameof(EquipmentList));
    }

    private bool EquipmentExists(int id)
    {
        return _context.Equipment.Any(e => e.Id == id);
    }

    // GET: Admin/Equipment/EquipmentDistribute
    public async Task<IActionResult> EquipmentDistribute()
    {
        // Get list of undistributed equipment (StoreId = null and Status = InStock)
        var unassignedDevices = await _context.Equipment
            .Include(d => d.Vendor)
            .Where(d => d.StoreId == null && d.Status == EquipmentStatus.InStock)
            .OrderBy(d => d.Name)
            .ToListAsync();

        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        
        return View("~/Areas/Admin/Views/Components/EquipmentDistribute.cshtml", unassignedDevices);
    }

    // POST: Admin/Equipment/EquipmentDistribute
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EquipmentDistribute(int[] deviceIds, int storeId)
    {
        if (deviceIds == null || deviceIds.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select at least one equipment to distribute.";
            return RedirectToAction(nameof(EquipmentDistribute));
        }

        try
        {
            var devices = await _context.Equipment
                .Where(d => deviceIds.Contains(d.Id))
                .ToListAsync();

            foreach (var device in devices)
            {
                device.StoreId = storeId;
                device.UpdatedDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Successfully distributed {devices.Count} equipment!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
        }

        return RedirectToAction(nameof(EquipmentList));
    }

    // GET: Admin/Equipment/EquipmentTransfer
    public async Task<IActionResult> EquipmentTransfer(int? fromStoreId)
    {
        var query = _context.Equipment
            .Include(d => d.Vendor)
            .Include(d => d.Store)
            .Where(d => d.Status == EquipmentStatus.InStock && d.StoreId != null)
            .AsQueryable();

        if (fromStoreId.HasValue)
        {
            query = query.Where(d => d.StoreId == fromStoreId.Value);
        }

        var devices = await query.OrderBy(d => d.Name).ToListAsync();

        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        ViewBag.SelectedFromStoreId = fromStoreId;

        return View("~/Areas/Admin/Views/Components/EquipmentTransfer.cshtml", devices);
    }

    // POST: Admin/Equipment/EquipmentTransfer
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EquipmentTransfer(int[] deviceIds, int toStoreId)
    {
        if (deviceIds == null || deviceIds.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select at least one equipment to transfer.";
            return RedirectToAction(nameof(EquipmentTransfer));
        }

        try
        {
            var devices = await _context.Equipment
                .Where(d => deviceIds.Contains(d.Id))
                .ToListAsync();

            foreach (var device in devices)
            {
                device.StoreId = toStoreId;
                device.UpdatedDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Successfully transferred {devices.Count} equipment!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
        }

        return RedirectToAction(nameof(EquipmentList));
    }

    // GET: Admin/Equipment/EquipmentInventory
    public async Task<IActionResult> EquipmentInventory(int? storeId)
    {
        var query = _context.Equipment
            .Include(d => d.Vendor)
            .Include(d => d.Store)
            .AsQueryable();

        if (storeId.HasValue)
        {
            query = query.Where(d => d.StoreId == storeId.Value);
        }

        var devices = await query.ToListAsync();

        // Statistics by status
        var stats = devices.GroupBy(d => d.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToList();

        // Statistics by store
        var storeStats = devices
            .Where(d => d.StoreId != null)
            .GroupBy(d => d.Store!.Name)
            .Select(g => new
            {
                StoreName = g.Key,
                Count = g.Count()
            })
            .ToList();

        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
        ViewBag.SelectedStoreId = storeId;
        ViewBag.StatusStats = stats;
        ViewBag.StoreStats = storeStats;

        return View("~/Areas/Admin/Views/Components/EquipmentInventory.cshtml", devices);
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

