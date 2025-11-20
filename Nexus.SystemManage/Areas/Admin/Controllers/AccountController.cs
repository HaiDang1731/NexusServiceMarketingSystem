using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly NexusDbContext _context;

    public AccountController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, NexusDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
    }

    // GET: Admin/Account/AccountList
    public async Task<IActionResult> AccountList(string? keyword, int? storeId)
    {
        try
        {
            var usersQuery = _userManager.Users
                .Include(u => u.Store)
                .Include(u => u.TechnicianProfile)
                    .ThenInclude(tp => tp.PrimaryStore)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var normalized = keyword.Trim();
                usersQuery = usersQuery.Where(u =>
                    (!string.IsNullOrEmpty(u.FullName) && EF.Functions.Like(u.FullName, $"%{normalized}%")) ||
                    EF.Functions.Like(u.Email, $"%{normalized}%"));
            }

            if (storeId.HasValue)
            {
                var targetStore = storeId.Value;
                usersQuery = usersQuery.Where(u =>
                    u.StoreId == targetStore ||
                    (u.TechnicianProfile != null && u.TechnicianProfile.PrimaryStoreId == targetStore));
            }

            var users = await usersQuery
                .OrderBy(u => u.FullName ?? u.UserName)
                .ToListAsync();

            // Load roles for each user
            var usersWithRoles = new List<object>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                usersWithRoles.Add(new { User = user, Roles = roles });
            }

            ViewBag.UsersWithRoles = usersWithRoles;
            ViewBag.Stores = await _context.Stores
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();
            ViewBag.FilterKeyword = keyword ?? string.Empty;
            ViewBag.FilterStoreId = storeId;
            return View("~/Areas/Admin/Views/Components/Account.cshtml");
        }
        catch (Exception ex)
        {
            // Log error and return view with empty data
            ViewBag.ErrorMessage = $"Error loading data: {ex.Message}";
            ViewBag.UsersWithRoles = new List<object>();
        return View("~/Areas/Admin/Views/Components/Account.cshtml");
        }
    }

    // GET: Admin/Account/AccountCreate
    public async Task<IActionResult> AccountCreate()
    {
        await LoadFormLookupsAsync();
        ViewBag.TechnicianProfile = null;
        var user = new ApplicationUser { IsActive = true, EmailConfirmed = true };
        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
    }

    // POST: Admin/Account/AccountCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountCreate(
        [Bind("UserName,Email,FullName,IsActive")] ApplicationUser user,
        string password,
        string role,
        int? storeId,
        string? technicianEmployeeCode,
        int? technicianStoreId)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            ModelState.AddModelError("Role", "Please select a role.");
        }

        if (string.Equals(role, "StoreStaff", StringComparison.OrdinalIgnoreCase) && !storeId.HasValue)
        {
            ModelState.AddModelError("StoreId", "Please select a responsible store.");
        }

        if (string.Equals(role, "Technician", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(technicianEmployeeCode))
            {
                ModelState.AddModelError("TechnicianEmployeeCode", "Please enter technician employee code.");
            }
            if (!technicianStoreId.HasValue)
            {
                ModelState.AddModelError("TechnicianStoreId", "Please select primary store.");
            }
            if (!string.IsNullOrWhiteSpace(technicianEmployeeCode))
            {
                technicianEmployeeCode = technicianEmployeeCode.Trim();
                var duplicateCode = await _context.TechnicianProfiles
                    .AnyAsync(tp => tp.EmployeeCode == technicianEmployeeCode);
                if (duplicateCode)
                {
                    ModelState.AddModelError("TechnicianEmployeeCode", "Employee code already exists, please choose another code.");
                }
            }
        }

        if (ModelState.IsValid)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Password", "Password is required.");
            }
            else if (password.Length < 6)
            {
                ModelState.AddModelError("Password", "Password must be at least 6 characters long.");
            }

            if (ModelState.IsValid)
            {
                user.EmailConfirmed = true;
                user.CreatedDate = DateTime.Now;
                user.UserName = user.Email; // Use email as username
                user.StoreId = storeId;

                var result = await _userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    // Assign role if provided
                    if (!string.IsNullOrWhiteSpace(role))
                    {
                        var roleExists = await _roleManager.RoleExistsAsync(role);
                        if (roleExists)
                        {
                            await _userManager.AddToRoleAsync(user, role);
                        }
                    }
                    await ApplyRoleMetadataAsync(user, role, storeId, technicianEmployeeCode, technicianStoreId);

                    TempData["SuccessMessage"] = "Account has been created successfully!";
                    return RedirectToAction(nameof(AccountList));
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }
        }

        await LoadFormLookupsAsync(role);
        ViewBag.TechnicianProfile = new TechnicianProfile
        {
            EmployeeCode = technicianEmployeeCode,
            PrimaryStoreId = technicianStoreId
        };
        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
    }

    // GET: Admin/Account/AccountEdit/id
    public async Task<IActionResult> AccountEdit(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        // Get user's current role
        var userRoles = await _userManager.GetRolesAsync(user);
        var currentRole = userRoles.FirstOrDefault();
        await LoadFormLookupsAsync(currentRole);
        ViewBag.TechnicianProfile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.UserId == user.Id);
        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
    }

    // POST: Admin/Account/AccountEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountEdit(
        string id,
        [Bind("Id,UserName,Email,FullName,IsActive,CreatedDate,StoreId")] ApplicationUser user,
        string? password,
        string? role,
        int? storeId,
        string? technicianEmployeeCode,
        int? technicianStoreId)
    {
        if (id != user.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                var existingUser = await _userManager.FindByIdAsync(id);
                if (existingUser == null)
                {
                    return NotFound();
                }

                var currentRoles = await _userManager.GetRolesAsync(existingUser);
                var targetRole = !string.IsNullOrWhiteSpace(role) ? role : currentRoles.FirstOrDefault();

                if (string.IsNullOrWhiteSpace(targetRole))
                {
                    ModelState.AddModelError("Role", "Please select a role.");
                }

                if (string.Equals(targetRole, "StoreStaff", StringComparison.OrdinalIgnoreCase) && !storeId.HasValue)
                {
                    ModelState.AddModelError("StoreId", "Please select a responsible store.");
                }

                if (string.Equals(targetRole, "Technician", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(technicianEmployeeCode))
                    {
                        ModelState.AddModelError("TechnicianEmployeeCode", "Please enter technician employee code.");
                    }
                    if (!technicianStoreId.HasValue)
                    {
                        ModelState.AddModelError("TechnicianStoreId", "Please select primary store.");
                    }
                    if (!string.IsNullOrWhiteSpace(technicianEmployeeCode))
                    {
                        technicianEmployeeCode = technicianEmployeeCode.Trim();
                        var duplicateCode = await _context.TechnicianProfiles
                            .AnyAsync(tp => tp.EmployeeCode == technicianEmployeeCode && tp.UserId != existingUser.Id);
                        if (duplicateCode)
                        {
                            ModelState.AddModelError("TechnicianEmployeeCode", "Employee code already exists, please choose another code.");
                        }
                    }
                }

                if (!ModelState.IsValid)
                {
                    await LoadFormLookupsAsync(targetRole);
                    ViewBag.TechnicianProfile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.UserId == existingUser.Id)
                        ?? new TechnicianProfile { EmployeeCode = technicianEmployeeCode, PrimaryStoreId = technicianStoreId };
                    return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
                }

                // Update user properties
                existingUser.UserName = user.Email;
                existingUser.Email = user.Email;
                existingUser.FullName = user.FullName;
                existingUser.IsActive = user.IsActive;

                // Update password if provided
                if (!string.IsNullOrWhiteSpace(password))
                {
                    if (password.Length < 6)
                    {
                        ModelState.AddModelError("Password", "Password must be at least 6 characters long.");
                        ViewBag.CurrentRole = (await _userManager.GetRolesAsync(existingUser)).FirstOrDefault();
                        ViewBag.Roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
                        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
                    }

                    var token = await _userManager.GeneratePasswordResetTokenAsync(existingUser);
                    var passwordResult = await _userManager.ResetPasswordAsync(existingUser, token, password);
                    if (!passwordResult.Succeeded)
                    {
                        foreach (var error in passwordResult.Errors)
                        {
                            ModelState.AddModelError("Password", error.Description);
                        }
                        ViewBag.CurrentRole = (await _userManager.GetRolesAsync(existingUser)).FirstOrDefault();
                        ViewBag.Roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
                        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
                    }
                }

                var updateResult = await _userManager.UpdateAsync(existingUser);
                if (updateResult.Succeeded)
                {
                    // Update role if provided
                    if (!string.IsNullOrWhiteSpace(role))
                    {
                        if (currentRoles.Any())
                        {
                            await _userManager.RemoveFromRolesAsync(existingUser, currentRoles);
                        }

                        var roleExists = await _roleManager.RoleExistsAsync(role);
                        if (roleExists)
                        {
                            await _userManager.AddToRoleAsync(existingUser, role);
                        }
                    }

                    await ApplyRoleMetadataAsync(existingUser, role ?? targetRole, storeId, technicianEmployeeCode, technicianStoreId);

                    TempData["SuccessMessage"] = "Account has been updated successfully!";
                    return RedirectToAction(nameof(AccountList));
                }
                else
                {
                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"An error occurred: {ex.Message}");
            }
        }

        var fallbackRole = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
        await LoadFormLookupsAsync(fallbackRole);
        ViewBag.TechnicianProfile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.UserId == user.Id)
            ?? new TechnicianProfile { EmployeeCode = technicianEmployeeCode, PrimaryStoreId = technicianStoreId };
        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
    }

    // POST: Admin/Account/AccountDelete/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountDelete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user != null)
        {
            // Prevent deleting yourself
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null && currentUser.Id == user.Id)
            {
                TempData["ErrorMessage"] = "You cannot delete your own account!";
                return RedirectToAction(nameof(AccountList));
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Account has been deleted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "An error occurred while deleting account: " + string.Join(", ", result.Errors.Select(e => e.Description));
            }
        }

        return RedirectToAction(nameof(AccountList));
    }

    private async Task LoadFormLookupsAsync(string? currentRole = null)
    {
        ViewBag.Roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        ViewBag.Stores = await _context.Stores
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();
        ViewBag.CurrentRole = currentRole;
    }

    private async Task ApplyRoleMetadataAsync(ApplicationUser user, string? role, int? storeId, string? technicianEmployeeCode, int? technicianStoreId)
    {
        if (string.Equals(role, "StoreStaff", StringComparison.OrdinalIgnoreCase))
        {
            if (storeId.HasValue)
            {
                user.StoreId = storeId.Value;
                await _userManager.UpdateAsync(user);
            }
        }
        else if (user.StoreId.HasValue)
        {
            user.StoreId = null;
            await _userManager.UpdateAsync(user);
        }

        if (string.Equals(role, "Technician", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(technicianEmployeeCode))
            {
                technicianEmployeeCode = $"TECH-{user.Id[..4]}";
            }

            var profile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.UserId == user.Id);
            if (profile == null)
            {
                profile = new TechnicianProfile
                {
                    UserId = user.Id,
                    EmployeeCode = technicianEmployeeCode,
                    PrimaryStoreId = technicianStoreId,
                    Status = TechnicianStatus.Available,
                    CreatedDate = DateTime.Now,
                    UpdatedDate = DateTime.Now
                };
                _context.TechnicianProfiles.Add(profile);
            }
            else
            {
                profile.EmployeeCode = technicianEmployeeCode;
                profile.PrimaryStoreId = technicianStoreId;
                profile.UpdatedDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();
        }
    }
}

