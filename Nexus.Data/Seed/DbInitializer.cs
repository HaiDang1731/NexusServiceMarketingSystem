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

        // Seed Technician Profiles
        await SeedTechnicianProfiles(context, userManager);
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
                FullName = "Bùi Hải Đăng",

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
                FullName = "Hải Đăng",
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
                FullName = "Hải Đăng",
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
                FullName = "Hải Đăng",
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

    private static async Task SeedTechnicianProfiles(NexusDbContext context, UserManager<ApplicationUser> userManager)
    {
        var technicianUser = await userManager.FindByEmailAsync("technician@nexus.com");
        if (technicianUser == null)
        {
            return;
        }

        var hasProfile = await context.TechnicianProfiles.AnyAsync(tp => tp.UserId == technicianUser.Id);
        if (hasProfile)
        {
            return;
        }

        var profile = new TechnicianProfile
        {
            UserId = technicianUser.Id,
            EmployeeCode = "TECH0001",
            Title = "Kỹ thuật viên",
            CoverageArea = "Hồ Chí Minh",
            SkillSet = "Installation, Survey",
            Certifications = "Default",
            Level = TechnicianLevel.FieldEngineer,
            Status = TechnicianStatus.Available,
            IsOnCall = true,
            DailyCapacity = 5,
            PrimaryStoreId = await context.Stores.Select(s => (int?)s.Id).FirstOrDefaultAsync(),
            AverageRating = 0,
            TotalCompletedTasks = 0,
            LastAssignedDate = DateTime.Now,
            CreatedDate = DateTime.Now,
            UpdatedDate = DateTime.Now
        };

        context.TechnicianProfiles.Add(profile);
        await context.SaveChangesAsync();
    }
}

