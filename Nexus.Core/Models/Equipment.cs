using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nexus.Core.Models;

public class Equipment
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Vui lòng nhập tên thiết bị")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Vui lòng nhập số serial")]
    [StringLength(100)]
    public string SerialNumber { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Vui lòng chọn loại thiết bị")]
    public DeviceType Type { get; set; }
    
    [StringLength(100)]
    public string Model { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Vui lòng nhập giá")]
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue, ErrorMessage = "Giá phải lớn hơn hoặc bằng 0")]
    public decimal Price { get; set; }
    
    public int WarrantyPeriodMonths { get; set; } = 12;
    
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;
    
    // Foreign Keys
    [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp")]
    public int VendorId { get; set; }
    public int? StoreId { get; set; }
    
    // Navigation properties
    public virtual Vendor Vendor { get; set; } = null!;
    public virtual Store? Store { get; set; }
}

public enum DeviceType
{
    Modem = 1,
    Router = 2,
    Switch = 3,
    Cable = 4,
    Phone = 5,
    Other = 6
}