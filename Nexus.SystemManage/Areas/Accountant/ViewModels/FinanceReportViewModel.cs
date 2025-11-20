using System;
using System.Collections.Generic;
using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Accountant.ViewModels;

public class FinanceReportViewModel
{
    public DateTime? FilterFrom { get; set; }
    public DateTime? FilterTo { get; set; }

    public decimal TotalRevenue { get; set; }
    public decimal PaidRevenue { get; set; }
    public decimal OutstandingRevenue { get; set; }
    public int TotalInvoices { get; set; }

    public IList<MonthlyRevenueStat> MonthlyRevenue { get; set; } = new List<MonthlyRevenueStat>();
    public IList<StoreRevenueStat> StoreRevenues { get; set; } = new List<StoreRevenueStat>();
    public IList<Invoice> LatestInvoices { get; set; } = new List<Invoice>();
}

public class MonthlyRevenueStat
{
    public string Label { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
}

public class StoreRevenueStat
{
    public string StoreName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
}

