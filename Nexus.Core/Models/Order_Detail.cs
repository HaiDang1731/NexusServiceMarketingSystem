namespace Nexus.Core.Models;

public class OrderDetail
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime CreatedDate { get; set; }

    // Foreign Keys
    public int OrderId { get; set; }
    public int DeviceId { get; set; }

    // Navigation properties
    public Order Order { get; set; } = null!;
    public Device Device { get; set; } = null!;
}
