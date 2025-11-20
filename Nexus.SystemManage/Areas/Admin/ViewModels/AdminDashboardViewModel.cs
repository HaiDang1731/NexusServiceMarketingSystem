using System.Collections.Generic;
using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Admin.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int TotalCustomers { get; set; }
    public int ActiveStores { get; set; }
    public int ActivePlans { get; set; }
    public decimal TotalInvoiceAmount { get; set; }
    public decimal OutstandingAmount { get; set; }

    public IList<StoreOrderStat> TopStores { get; set; } = new List<StoreOrderStat>();
    public IList<PlanUsageStat> PlanUsage { get; set; } = new List<PlanUsageStat>();
    public IList<Order> RecentOrders { get; set; } = new List<Order>();
}

public class StoreOrderStat
{
    public string StoreName { get; set; } = string.Empty;
    public int OrderCount { get; set; }
}

public class PlanUsageStat
{
    public string PlanName { get; set; } = string.Empty;
    public int OrderCount { get; set; }
}

