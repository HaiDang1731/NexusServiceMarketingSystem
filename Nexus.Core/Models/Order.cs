namespace Nexus.Core.Models;

public class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty; // Pending, Processing, Completed, Cancelled
    public string? Notes { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }

    // Foreign Keys
    public string UserId { get; set; } = string.Empty;
    public int StoreId { get; set; }

    // Navigation properties
    public ApplicationUser ApplicationUser { get; set; } = null!;
    public Store Store { get; set; } = null!;
    public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    public Payment? Payment { get; set; }
}
