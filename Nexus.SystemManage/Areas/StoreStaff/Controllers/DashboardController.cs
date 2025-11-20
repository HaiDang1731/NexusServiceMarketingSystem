using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;
using Nexus.SystemManage.Areas.StoreStaff.ViewModels;
using System.Security.Claims;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class DashboardController : Controller
{
    private readonly NexusDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(NexusDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var staffStoreId = await GetCurrentStoreIdAsync();
        var today = DateTime.Today;
        var todayEnd = today.AddDays(1);

        // Lấy thông tin cửa hàng
        Store? currentStore = null;
        if (staffStoreId.HasValue)
        {
            currentStore = await _context.Stores.FirstOrDefaultAsync(s => s.Id == staffStoreId.Value);
        }

        // Query đơn hàng
        var orderQuery = _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Plans)
            .Include(o => o.Store)
            .AsQueryable();

        if (staffStoreId.HasValue)
        {
            orderQuery = orderQuery.Where(o => o.StoreId == staffStoreId.Value);
        }

        // Thống kê đơn hàng
        var totalOrders = await orderQuery.CountAsync();
        var pendingOrders = await orderQuery.CountAsync(o => o.Status == OrderStatus.Pending);
        var confirmedOrders = await orderQuery.CountAsync(o => o.Status == OrderStatus.Confirmed);
        var activatedOrders = await orderQuery.CountAsync(o => o.Status == OrderStatus.Activated);
        var cancelledOrders = await orderQuery.CountAsync(o => o.Status == OrderStatus.Cancelled);

        // Thống kê khách hàng
        var customerQuery = _context.Orders
            .Where(o => staffStoreId.HasValue ? o.StoreId == staffStoreId.Value : true)
            .Select(o => o.Customer)
            .Distinct()
            .AsQueryable();

        var totalCustomers = await customerQuery.CountAsync();
        var newCustomersToday = await customerQuery
            .CountAsync(c => c.CreatedDate >= today && c.CreatedDate < todayEnd);

        // Thống kê doanh thu
        var totalRevenue = await orderQuery.SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
        var todayRevenue = await orderQuery
            .Where(o => o.OrderDate >= today && o.OrderDate < todayEnd)
            .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

        // Tính số tiền còn phải thu (từ hóa đơn)
        var outstandingAmount = await _context.Invoices
            .Where(i => staffStoreId.HasValue ? i.Order.StoreId == staffStoreId.Value : true)
            .SumAsync(i => (decimal?)i.OutstandingAmount) ?? 0m;

        // Đơn hàng gần đây (10 đơn mới nhất)
        var recentOrders = await orderQuery
            .OrderByDescending(o => o.OrderDate)
            .Take(10)
            .ToListAsync();

        // Khách hàng mới (5 khách hàng mới nhất)
        var newCustomers = await customerQuery
            .OrderByDescending(c => c.CreatedDate)
            .Take(5)
            .ToListAsync();

        // Đơn hàng cần xử lý gấp (Pending và Confirmed, sắp xếp theo ngày đặt)
        var urgentOrders = await orderQuery
            .Where(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Confirmed)
            .OrderBy(o => o.OrderDate)
            .Take(5)
            .ToListAsync();

        var viewModel = new StoreStaffDashboardViewModel
        {
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            ConfirmedOrders = confirmedOrders,
            ActivatedOrders = activatedOrders,
            CancelledOrders = cancelledOrders,
            TotalCustomers = totalCustomers,
            NewCustomersToday = newCustomersToday,
            TotalRevenue = totalRevenue,
            TodayRevenue = todayRevenue,
            OutstandingAmount = outstandingAmount,
            RecentOrders = recentOrders,
            NewCustomers = newCustomers,
            UrgentOrders = urgentOrders,
            CurrentStore = currentStore
        };

        return View("~/Areas/StoreStaff/Views/Components/Dashboard.cshtml", viewModel);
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

