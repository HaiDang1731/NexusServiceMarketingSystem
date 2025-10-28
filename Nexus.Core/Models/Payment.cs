using Nexus.Core.Enums;

namespace Nexus.Core.Models;

public class Payment
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // Pending, Completed, Failed, Refunded
    public DateTime PaymentDate { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedDate { get; set; }

    // Foreign Key
    public int OrderId { get; set; }

    // Navigation property
    public Order Order { get; set; } = null!;
}
