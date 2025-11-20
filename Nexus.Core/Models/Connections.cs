using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nexus.Core.Models;

public class Connections
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(200)]
    public string ServiceName { get; set; } = string.Empty;
    
    [Required]
    public ServiceType ServiceType { get; set; }
    
    [Required]
    [StringLength(16)]
    public string ConnectionId { get; set; } = string.Empty; // Account Number
    
    [StringLength(50)]
    public string Username { get; set; } = string.Empty;
    
    [StringLength(50)]
    public string Password { get; set; } = string.Empty;
    
    [StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal MonthlyFee { get; set; }
    
    [Required]
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Pending;
    
    public DateTime StartDate { get; set; } = DateTime.Now;
    public DateTime? EndDate { get; set; }
    public DateTime? SuspensionDate { get; set; }
    
    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;
    
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;

    // Foreign Keys
    public string UserId { get; set; } = string.Empty;
    public int OrderId { get; set; }

    // Navigation properties
    public virtual ApplicationUser ApplicationUser { get; set; } = null!;
    public virtual Order Order { get; set; } = null!;
}

public enum ConnectionStatus
{
    Pending = 1,      // Chờ kích hoạt
    Active = 2,       // Đang hoạt động
    Suspended = 3,    // Tạm ngưng
    Terminated = 4    // Đã hủy
}
