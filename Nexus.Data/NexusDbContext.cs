using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data.Configurations;

namespace Nexus.Data;

public class NexusDbContext : DbContext
{
    public NexusDbContext(DbContextOptions<NexusDbContext> options)
        : base(options)
    {
    }
    
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Connections> Connections { get; set; }
    public DbSet<Device> Devices { get; set; }
    public DbSet<Order_detail> Order_details { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }

}

