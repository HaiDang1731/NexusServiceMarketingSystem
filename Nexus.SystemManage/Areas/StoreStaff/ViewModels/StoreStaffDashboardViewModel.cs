using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.StoreStaff.ViewModels;

public class StoreStaffDashboardViewModel
{
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int ConfirmedOrders { get; set; }
    public int ActivatedOrders { get; set; }
    public int CancelledOrders { get; set; }
    
    public int TotalCustomers { get; set; }
    public int NewCustomersToday { get; set; }
    
    public decimal TotalRevenue { get; set; }
    public decimal TodayRevenue { get; set; }
    public decimal OutstandingAmount { get; set; }
    
    public List<Order> RecentOrders { get; set; } = new();
    public List<Customer> NewCustomers { get; set; } = new();
    public List<Order> UrgentOrders { get; set; } = new(); // Đơn hàng cần xử lý gấp
    
    public Store? CurrentStore { get; set; }
}

