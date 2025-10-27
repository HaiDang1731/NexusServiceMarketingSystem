using Nexus.Core.Enums;

namespace Nexus.Core.Models;

public class Account
{
    public int Id { get; set; }
    public string? Image { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }

    // Navigation properties
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Connections> Connections { get; set; } = new List<Connections>();
}