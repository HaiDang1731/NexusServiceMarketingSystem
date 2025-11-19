using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;

namespace Nexus.Data;

public class NexusDbContext : IdentityDbContext<ApplicationUser>
{
    public NexusDbContext(DbContextOptions<NexusDbContext> options)
        : base(options)
    {
    }
    
    // Identity Users are managed by IdentityDbContext
    // public DbSet<Account> Accounts { get; set; } // Replaced by ApplicationUser (Identity)
    
    // Core Business Entities
    public DbSet<Store> Stores { get; set; }
    public DbSet<Vendor> Vendors { get; set; }
    public DbSet<Equipment> Equipment { get; set; }
    public DbSet<Service> Services { get; set; }
    public DbSet<Plans> Plans { get; set; }
    public DbSet<Connections> Connections { get; set; }
    public DbSet<TechnicianProfile> TechnicianProfiles { get; set; }
    public DbSet<TechnicianTask> TechnicianTasks { get; set; }
    
    // New Business Entities
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderActivity> OrderActivities { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Feedback> Feedbacks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure ApplicationUser (Identity User)
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(e => e.FullName).HasMaxLength(200);
            entity.Property(e => e.Image).HasMaxLength(500);
            entity.HasOne(e => e.Store)
                .WithMany(s => s.StaffMembers)
                .HasForeignKey(e => e.StoreId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure Store entity
        modelBuilder.Entity<Store>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Address).IsRequired().HasMaxLength(500);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(200);
        });

        // Configure Vendor entity
        modelBuilder.Entity<Vendor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ContactPerson).HasMaxLength(200);
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.Address).HasMaxLength(500);
        });

        // Configure Equipment entity
        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.SerialNumber).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.SerialNumber).IsUnique();
            entity.Property(e => e.Model).HasMaxLength(100);
            entity.Property(e => e.Price).HasColumnType("decimal(18,2)");

            entity.HasOne(d => d.Vendor)
                .WithMany(s => s.Equipment)
                .HasForeignKey(d => d.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Store)
                .WithMany(s => s.Equipment)
                .HasForeignKey(d => d.StoreId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(d => d.Order)
                .WithMany()
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(d => d.Connection)
                .WithMany()
                .HasForeignKey(d => d.ConnectionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure Order entity
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OrderNumber).IsRequired().HasMaxLength(11);
            entity.HasIndex(e => e.OrderNumber).IsUnique();
            entity.Property(e => e.InstallationAddress).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.SecurityDeposit).HasColumnType("decimal(18,2)");

            entity.HasOne(o => o.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Plans)
                .WithMany(sp => sp.Orders)
                .HasForeignKey(o => o.PlansId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Store)
                .WithMany(s => s.Orders)
                .HasForeignKey(o => o.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Technician)
                .WithMany()
                .HasForeignKey(o => o.TechnicianId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<OrderActivity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.CreatedBy).HasMaxLength(150);

            entity.HasOne(a => a.Order)
                .WithMany(o => o.Activities)
                .HasForeignKey(a => a.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });


        // Configure Payment entity
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PaymentNumber).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.PaymentNumber).IsUnique();
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ReferenceNumber).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(1000);

            entity.HasOne(p => p.Invoice)
                .WithMany(i => i.Payments)
                .HasForeignKey(p => p.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Connections entity
        modelBuilder.Entity<Connections>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ServiceName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ConnectionId).IsRequired().HasMaxLength(16);
            entity.HasIndex(e => e.ConnectionId).IsUnique();
            entity.Property(e => e.MonthlyFee).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Status).IsRequired();

            entity.HasOne(c => c.ApplicationUser)
                .WithMany(a => a.Connections)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Order)
                .WithMany(o => o.Connections)
                .HasForeignKey(c => c.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure TechnicianProfile entity
        modelBuilder.Entity<TechnicianProfile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeCode).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.EmployeeCode).IsUnique();
            entity.Property(e => e.Title).HasMaxLength(100);
            entity.Property(e => e.CoverageArea).HasMaxLength(300);
            entity.Property(e => e.SkillSet).HasMaxLength(500);
            entity.Property(e => e.Certifications).HasMaxLength(500);
            entity.Property(e => e.AverageRating).HasColumnType("decimal(4,2)");

            entity.HasOne(tp => tp.User)
                .WithOne(u => u.TechnicianProfile)
                .HasForeignKey<TechnicianProfile>(tp => tp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(tp => tp.PrimaryStore)
                .WithMany(s => s.Technicians)
                .HasForeignKey(tp => tp.PrimaryStoreId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure TechnicianTask entity
        modelBuilder.Entity<TechnicianTask>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Location).HasMaxLength(300);
            entity.Property(e => e.CustomerContact).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.RequiredEquipment).HasMaxLength(500);

            entity.HasOne(tt => tt.Technician)
                .WithMany(tp => tp.Tasks)
                .HasForeignKey(tt => tt.TechnicianProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(tt => tt.Order)
                .WithMany(o => o.TechnicianTasks)
                .HasForeignKey(tt => tt.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

