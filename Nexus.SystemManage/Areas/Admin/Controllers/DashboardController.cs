using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;
using Nexus.SystemManage.Areas.Admin.ViewModels;
using Nexus.SystemManage.Models;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ILogger<DashboardController> _logger;
    private readonly NexusDbContext _context;

    public DashboardController(ILogger<DashboardController> logger, NexusDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var totalOrders = await _context.Orders.CountAsync();
        var pendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Confirmed);
        var totalCustomers = await _context.Customers.CountAsync();
        var activeStores = await _context.Stores.CountAsync(s => s.IsActive);
        var activePlans = await _context.Plans.CountAsync(p => p.IsActive);

        var invoiceSummary = await _context.Invoices
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Sum(x => (decimal?)x.TotalAmount) ?? 0m,
                Outstanding = g.Sum(x => (decimal?)x.OutstandingAmount) ?? 0m
            })
            .FirstOrDefaultAsync() ?? new { Total = 0m, Outstanding = 0m };

        var topStores = await _context.Orders
            .Include(o => o.Store)
            .GroupBy(o => o.Store.Name)
            .Select(g => new StoreOrderStat
            {
                StoreName = g.Key ?? "Không xác định",
                OrderCount = g.Count()
            })
            .OrderByDescending(s => s.OrderCount)
            .Take(5)
            .ToListAsync();

        var planUsage = await _context.Orders
            .Include(o => o.Plans)
            .GroupBy(o => o.Plans.Name)
            .Select(g => new PlanUsageStat
            {
                PlanName = g.Key ?? "Gói chưa xác định",
                OrderCount = g.Count()
            })
            .OrderByDescending(p => p.OrderCount)
            .Take(5)
            .ToListAsync();

        var recentOrders = await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Store)
            .Include(o => o.Plans)
            .OrderByDescending(o => o.CreatedDate)
            .Take(6)
            .ToListAsync();

        var viewModel = new AdminDashboardViewModel
        {
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            TotalCustomers = totalCustomers,
            ActiveStores = activeStores,
            ActivePlans = activePlans,
            TotalInvoiceAmount = invoiceSummary.Total,
            OutstandingAmount = invoiceSummary.Outstanding,
            TopStores = topStores,
            PlanUsage = planUsage,
            RecentOrders = recentOrders
        };

        return View("~/Areas/Admin/Views/Components/Dashboard.cshtml", viewModel);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

