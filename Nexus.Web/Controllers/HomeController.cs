using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Data;
using Nexus.Web.Models;

namespace Nexus.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly NexusDbContext _context;

    public HomeController(ILogger<HomeController> logger, NexusDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var featuredPlans = await _context.Plans
            .Include(p => p.Service)
            .Where(p => p.IsActive)
            .OrderBy(p => p.Price)
            .Take(3)
            .ToListAsync();

        return View("~/Views/Components/Index.cshtml", featuredPlans);
    }

    public IActionResult Contact()
    {
        return View("~/Views/Components/Contact.cshtml");
    }
    public IActionResult About()
    {
        return View("~/Views/Components/About.cshtml");
    }

    public IActionResult Privacy()
    {
        return View("~/Views/Components/Privacy.cshtml");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
