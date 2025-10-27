using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexus.Core.Models;

namespace Nexus.Data.Seed;

public static class DbInitializer
{
    public static async Task Initialize(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<NexusDbContext>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Ensure database is created
        await context.Database.MigrateAsync();

        // Seed Roles
        await SeedRoles(roleManager);

        // Seed Users
        await SeedUsers(userManager);
    }

    private static async Task SeedRoles(RoleManager<IdentityRole> roleManager)
    {
        string[] roleNames = { "Admin", "Technician", "StoreStaff", "Accountant" };

        foreach (var roleName in roleNames)
        {
            var roleExist = await roleManager.RoleExistsAsync(roleName);
            if (!roleExist)
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    private static async Task SeedUsers(UserManager<ApplicationUser> userManager)
    {
        // Create Admin user
        if (await userManager.FindByEmailAsync("admin@nexus.com") == null)
        {
            var adminUser = new ApplicationUser
            {
                UserName = "admin@nexus.com",
                Email = "admin@nexus.com",
                FullName = "System Administrator",
                EmailConfirmed = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            var result = await userManager.CreateAsync(adminUser, "Admin@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // Create Technician user
        if (await userManager.FindByEmailAsync("technician@nexus.com") == null)
        {
            var techUser = new ApplicationUser
            {
                UserName = "technician@nexus.com",
                Email = "technician@nexus.com",
                FullName = "John Technician",
                EmailConfirmed = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            var result = await userManager.CreateAsync(techUser, "Tech@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(techUser, "Technician");
            }
        }

        // Create StoreStaff user
        if (await userManager.FindByEmailAsync("staff@nexus.com") == null)
        {
            var staffUser = new ApplicationUser
            {
                UserName = "staff@nexus.com",
                Email = "staff@nexus.com",
                FullName = "Jane Staff",
                EmailConfirmed = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            var result = await userManager.CreateAsync(staffUser, "Staff@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(staffUser, "StoreStaff");
            }
        }

        // Create Accountant user
        if (await userManager.FindByEmailAsync("accountant@nexus.com") == null)
        {
            var accountantUser = new ApplicationUser
            {
                UserName = "accountant@nexus.com",
                Email = "accountant@nexus.com",
                FullName = "Bob Accountant",
                EmailConfirmed = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            var result = await userManager.CreateAsync(accountantUser, "Account@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(accountantUser, "Accountant");
            }
        }
    }
}

