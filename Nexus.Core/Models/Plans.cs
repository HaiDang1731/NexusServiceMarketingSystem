namespace Nexus.Core.Models;

public class Plans
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Speed { get; set; } = string.Empty;
    public string?  Description { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }

    // Foreign Keys
    public int ServiceId { get; set; }

    // Navigation properties
    public Service Service { get; set; } = null!;
}
