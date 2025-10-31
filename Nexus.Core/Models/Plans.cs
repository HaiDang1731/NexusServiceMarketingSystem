using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nexus.Core.Models;

public class Plans
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public ServiceType Type { get; set; }
    
    [StringLength(50)]
    public string Speed { get; set; } = string.Empty; // 28Kbps, 56Kbps, 64Kbps, 128Kbps
    
    [StringLength(500)]
    public string? Description { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }
    
    public int DurationMonths { get; set; } = 1;
    
    public int? HoursLimit { get; set; } // null = unlimited
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal SecurityDeposit { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;

    // Foreign Keys
    public int ServiceId { get; set; }

    // Navigation properties
    public virtual Service Service { get; set; } = null!;
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}

public enum ServiceType
{
    DialUp = 1,
    Broadband = 2,
    Landline = 3
}
