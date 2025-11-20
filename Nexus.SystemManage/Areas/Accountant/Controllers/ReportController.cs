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
public class ReportController : Controller
{
    private readonly NexusDbContext _context;

    public ReportController(NexusDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> ReportList(DateTime? fromDate, DateTime? toDate)
    {
        var invoiceQuery = _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Order)
                .ThenInclude(o => o.Store)
            .AsQueryable();

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            invoiceQuery = invoiceQuery.Where(i => i.InvoiceDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date.AddDays(1);
            invoiceQuery = invoiceQuery.Where(i => i.InvoiceDate < to);
        }

        var invoices = await invoiceQuery.ToListAsync();

        var totalRevenue = invoices.Sum(i => i.TotalAmount);
        var paidRevenue = invoices.Sum(i => i.PaidAmount);
        var outstandingRevenue = invoices.Sum(i => i.OutstandingAmount);

        var monthlyRevenue = invoices
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .Select(g => new MonthlyRevenueStat
            {
                Label = $"{g.Key.Month:00}/{g.Key.Year}",
                TotalAmount = g.Sum(i => i.TotalAmount),
                PaidAmount = g.Sum(i => i.PaidAmount)
            })
            .OrderBy(stat => stat.Label)
            .ToList();

        var storeRevenue = invoices
            .GroupBy(i => i.Order?.Store?.Name ?? "Không xác định")
            .Select(g => new StoreRevenueStat
            {
                StoreName = g.Key,
                TotalAmount = g.Sum(i => i.TotalAmount),
                OutstandingAmount = g.Sum(i => i.OutstandingAmount)
            })
            .OrderByDescending(stat => stat.TotalAmount)
            .ToList();

        var viewModel = new FinanceReportViewModel
        {
            FilterFrom = fromDate,
            FilterTo = toDate,
            TotalRevenue = totalRevenue,
            PaidRevenue = paidRevenue,
            OutstandingRevenue = outstandingRevenue,
            TotalInvoices = invoices.Count,
            MonthlyRevenue = monthlyRevenue,
            StoreRevenues = storeRevenue,
            LatestInvoices = invoices.OrderByDescending(i => i.InvoiceDate).Take(10).ToList()
        };

        return View("~/Areas/Accountant/Views/Components/Reports.cshtml", viewModel);
    }
}

