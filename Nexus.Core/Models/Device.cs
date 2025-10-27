namespace Nexus.Core.Models;

public class Device
{
    public int Id { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }

    // Foreign Keys
    public int VendorId { get; set; }
    public int? StoreId { get; set; }

    // Navigation properties
    public Vendor Vendor { get; set; } = null!;
    public Store? Store { get; set; }
    public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
