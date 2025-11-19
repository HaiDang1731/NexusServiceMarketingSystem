using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;

namespace Nexus.Core.Models;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
    public string? Image { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime? LastLoginDate { get; set; }
    public int? StoreId { get; set; }

    // Navigation properties
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Connections> Connections { get; set; } = new List<Connections>();
    public TechnicianProfile? TechnicianProfile { get; set; }
    public Store? Store { get; set; }
}

