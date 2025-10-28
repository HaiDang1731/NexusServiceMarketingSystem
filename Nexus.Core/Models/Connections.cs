namespace Nexus.Core.Models;

public class Connections
{
    public int Id { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ServiceType { get; set; } = string.Empty; // Internet, TV, Phone, etc.
    public string ConnectionId { get; set; } = string.Empty;
    public decimal MonthlyFee { get; set; }
    public string Status { get; set; } = string.Empty; // Active, Inactive, Suspended
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }

    // Foreign Key
    public string UserId { get; set; } = string.Empty;

    // Navigation property
    public ApplicationUser ApplicationUser { get; set; } = null!;
}
