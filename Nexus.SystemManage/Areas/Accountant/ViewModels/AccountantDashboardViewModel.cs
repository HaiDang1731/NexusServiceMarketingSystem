using System.Collections.Generic;
using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Accountant.ViewModels;

public class AccountantDashboardViewModel
{
    public int TotalInvoices { get; set; }
    public int PendingInvoices { get; set; }
    public int PaidInvoices { get; set; }
    public int OverdueInvoices { get; set; }

    public decimal TotalRevenue { get; set; }
    public decimal CollectedRevenue { get; set; }
    public decimal OutstandingRevenue { get; set; }

    public IList<MonthlyRevenuePoint> MonthlyRevenue { get; set; } = new List<MonthlyRevenuePoint>();
    public IList<Invoice> OverdueInvoiceSamples { get; set; } = new List<Invoice>();
    public IList<Payment> RecentPayments { get; set; } = new List<Payment>();
}

public class MonthlyRevenuePoint
{
    public string Label { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal CollectedAmount { get; set; }
}

