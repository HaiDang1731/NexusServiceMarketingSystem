using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;
using Nexus.SystemManage.Areas.Accountant.ViewModels;

namespace Nexus.SystemManage.Areas.Accountant.Controllers;

[Area("Accountant")]
[Authorize(Roles = "Accountant")]
public class DashboardController : Controller
{
    private readonly NexusDbContext _context;

    public DashboardController(NexusDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var totalInvoices = await _context.Invoices.CountAsync();
        var pendingInvoices = await _context.Invoices.CountAsync(i => i.Status == InvoiceStatus.Pending);
        var paidInvoices = await _context.Invoices.CountAsync(i => i.Status == InvoiceStatus.Paid);
        var overdueInvoices = await _context.Invoices.CountAsync(i => i.Status == InvoiceStatus.Overdue || (i.OutstandingAmount > 0 && i.DueDate < DateTime.Now));

        var totalRevenue = await _context.Invoices.SumAsync(i => (decimal?)i.TotalAmount) ?? 0m;
        var collectedRevenue = await _context.Invoices.SumAsync(i => (decimal?)i.PaidAmount) ?? 0m;
        var outstandingRevenue = await _context.Invoices.SumAsync(i => (decimal?)i.OutstandingAmount) ?? 0m;

        var recentPayments = await _context.Payments
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Customer)
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Order)
                    .ThenInclude(o => o.Store)
            .OrderByDescending(p => p.PaymentDate)
            .Take(5)
            .ToListAsync();

        var overdueList = await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Order)
                .ThenInclude(o => o.Store)
            .Where(i => i.OutstandingAmount > 0 && i.DueDate < DateTime.Now)
            .OrderByDescending(i => i.DueDate)
            .Take(5)
            .ToListAsync();

        var sixMonthsAgo = DateTime.Now.AddMonths(-5);
        var monthlyRevenueData = await _context.Invoices
            .Where(i => i.InvoiceDate >= new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1))
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                TotalAmount = g.Sum(i => i.TotalAmount),
                CollectedAmount = g.Sum(i => i.PaidAmount)
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToListAsync();

        var monthlyRevenue = monthlyRevenueData.Select(x => new MonthlyRevenuePoint
        {
            Label = $"{x.Month:00}/{x.Year}",
            TotalAmount = x.TotalAmount,
            CollectedAmount = x.CollectedAmount
        }).ToList();

        var viewModel = new AccountantDashboardViewModel
        {
            TotalInvoices = totalInvoices,
            PendingInvoices = pendingInvoices,
            PaidInvoices = paidInvoices,
            OverdueInvoices = overdueInvoices,
            TotalRevenue = totalRevenue,
            CollectedRevenue = collectedRevenue,
            OutstandingRevenue = outstandingRevenue,
            MonthlyRevenue = monthlyRevenue,
            RecentPayments = recentPayments,
            OverdueInvoiceSamples = overdueList
        };

        return View("~/Areas/Accountant/Views/Components/Index.cshtml", viewModel);
    }
}

