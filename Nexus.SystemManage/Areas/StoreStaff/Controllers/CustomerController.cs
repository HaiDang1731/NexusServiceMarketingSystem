using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;
using System.Security.Claims;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class CustomerController : Controller
{
    private readonly NexusDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomerController(NexusDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> CustomerList(string? keyword = null)
    {
        var staffStoreId = await GetCurrentStoreIdAsync();

        // Get list of customers with orders at this store
        var customerQuery = _context.Orders
            .Where(o => staffStoreId.HasValue ? o.StoreId == staffStoreId.Value : true)
            .Select(o => o.Customer)
            .Distinct()
            .AsQueryable();

        // Search by keyword
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            customerQuery = customerQuery.Where(c =>
                c.FullName.Contains(keyword) ||
                c.PhoneNumber.Contains(keyword) ||
                (c.Email != null && c.Email.Contains(keyword)) ||
                c.Address.Contains(keyword));
        }

        var customers = await customerQuery
            .OrderByDescending(c => c.CreatedDate)
            .ToListAsync();

        // Get additional information for each customer (order count, latest order, total amount)
        var customerDetails = new List<CustomerWithOrderInfo>();
        foreach (var customer in customers)
        {
            var orders = await _context.Orders
                .Where(o => o.CustomerId == customer.Id && 
                           (staffStoreId.HasValue ? o.StoreId == staffStoreId.Value : true))
                .Include(o => o.Plans)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var latestOrder = orders.FirstOrDefault();
            var totalSpent = orders.Sum(o => o.TotalAmount);

            customerDetails.Add(new CustomerWithOrderInfo
            {
                Customer = customer,
                OrderCount = orders.Count,
                LatestOrderDate = latestOrder?.OrderDate,
                LatestOrderNumber = latestOrder?.OrderNumber,
                TotalSpent = totalSpent,
                LatestOrderStatus = latestOrder?.Status
            });
        }

        ViewBag.Keyword = keyword;
        return View("~/Areas/StoreStaff/Views/Components/Customers.cshtml", customerDetails);
    }

    public async Task<IActionResult> Details(int id)
    {
        var staffStoreId = await GetCurrentStoreIdAsync();

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer == null)
        {
            return NotFound();
        }

        var orders = await _context.Orders
            .Where(o => o.CustomerId == id && 
                       (staffStoreId.HasValue ? o.StoreId == staffStoreId.Value : true))
            .Include(o => o.Plans)
            .Include(o => o.Store)
            .Include(o => o.Technician)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        ViewBag.Orders = orders;
        return View("~/Areas/StoreStaff/Views/Components/CustomerDetails.cshtml", customer);
    }

    private async Task<int?> GetCurrentStoreIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _userManager.Users
            .Where(u => u.Id == userId)
            .Select(u => (int?)u.StoreId)
            .FirstOrDefaultAsync();
    }
}

// ViewModel to display customer information with order information
public class CustomerWithOrderInfo
{
    public Customer Customer { get; set; } = null!;
    public int OrderCount { get; set; }
    public DateTime? LatestOrderDate { get; set; }
    public string? LatestOrderNumber { get; set; }
    public decimal TotalSpent { get; set; }
    public OrderStatus? LatestOrderStatus { get; set; }
}

