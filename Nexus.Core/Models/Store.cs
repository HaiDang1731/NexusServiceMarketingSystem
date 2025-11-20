using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Nexus.Core.Models;

public class Store
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;

    [Required]
    [StringLength(3)]
    public string CityCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }

    // Navigation properties
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
    public ICollection<TechnicianProfile> Technicians { get; set; } = new List<TechnicianProfile>();
    public ICollection<ApplicationUser> StaffMembers { get; set; } = new List<ApplicationUser>();
}
