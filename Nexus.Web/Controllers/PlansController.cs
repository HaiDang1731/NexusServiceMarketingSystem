using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.Web.Controllers;

public class PlansController : Controller
{
    private readonly NexusDbContext _context;

    public PlansController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Plans
    public async Task<IActionResult> Index(string category = "", ServiceType? type = null)
    {
        var query = _context.Plans
            .Include(p => p.Service)
            .Where(p => p.IsActive)
            .AsQueryable();

        // Filter by service category
        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(p => p.Service != null && p.Service.Category == category);
        }

        // Filter by service type
        if (type.HasValue)
        {
            query = query.Where(p => p.Type == type.Value);
        }

        var plans = await query
            .OrderBy(p => p.Price)
            .ToListAsync();

        // Get all categories for filter
        ViewBag.Categories = await _context.Services
            .Where(s => s.IsActive)
            .Select(s => s.Category)
            .Distinct()
            .ToListAsync();

        ViewBag.SelectedCategory = category;
        ViewBag.SelectedType = type;

        return View(plans);
    }

    // GET: Plans/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var plan = await _context.Plans
            .Include(p => p.Service)
            .FirstOrDefaultAsync(m => m.Id == id && m.IsActive);

        if (plan == null)
        {
            return NotFound();
        }

        return View(plan);
    }

    // GET: Plans/Register/5
    public async Task<IActionResult> Register(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var plan = await _context.Plans
            .Include(p => p.Service)
            .FirstOrDefaultAsync(m => m.Id == id && m.IsActive);

        if (plan == null)
        {
            return NotFound();
        }

        // Load stores for selection
        ViewBag.Stores = await _context.Stores
            .Where(s => s.IsActive)
            .ToListAsync();

        return View(plan);
    }
}

