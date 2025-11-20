using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Technician.ViewModels;

public class TechnicianDashboardViewModel
{
    public int TotalTasks { get; set; }
    public int PendingTasks { get; set; }
    public int ScheduledTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int FailedTasks { get; set; }
    public int CancelledTasks { get; set; }
    
    public int FeasibilityTasks { get; set; }
    public int InstallationTasks { get; set; }
    public int ActiveConnections { get; set; }
    
    public List<TechnicianTask> RecentTasks { get; set; } = new();
    public List<TechnicianTask> UrgentTasks { get; set; } = new(); // Urgent tasks requiring immediate attention
    public List<Connections> RecentConnections { get; set; } = new();
    
    public TechnicianProfile? Profile { get; set; }
    public Store? PrimaryStore { get; set; }
}

