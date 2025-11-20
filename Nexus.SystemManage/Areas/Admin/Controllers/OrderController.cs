using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrderController : Controller
{
    private readonly NexusDbContext _context;

    public OrderController(NexusDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        return RedirectToAction(nameof(OrderList));
    }

    public async Task<IActionResult> OrderList(string? keyword, int? storeId, OrderStatus? status)
    {
        var ordersQuery = _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Store)
            .Include(o => o.Plans)
            .OrderByDescending(o => o.CreatedDate)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var keywordLower = keyword.Trim().ToLower();
            ordersQuery = ordersQuery.Where(o =>
                o.OrderNumber.ToLower().Contains(keywordLower) ||
                (o.Customer.FullName != null && o.Customer.FullName.ToLower().Contains(keywordLower)) ||
                (o.Customer.Email != null && o.Customer.Email.ToLower().Contains(keywordLower)) ||
                (o.Customer.PhoneNumber != null && o.Customer.PhoneNumber.Contains(keywordLower)));
        }

        if (storeId.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.StoreId == storeId.Value);
        }

        if (status.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.Status == status.Value);
        }

        var orders = await ordersQuery.ToListAsync();
        var stores = await _context.Stores.OrderBy(s => s.Name).ToListAsync();

        ViewBag.Keyword = keyword ?? string.Empty;
        ViewBag.StoreId = storeId;
        ViewBag.StatusFilter = status;
        ViewBag.Stores = stores;

        return View("~/Areas/Admin/Views/Components/Orders.cshtml", orders);
    }
}

