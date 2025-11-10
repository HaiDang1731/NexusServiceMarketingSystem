using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AccountController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // GET: Admin/Account/AccountList
    public async Task<IActionResult> AccountList()
    {
        try
        {
            var users = await _userManager.Users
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
            return View("~/Areas/Admin/Views/Components/Account.cshtml");
        }
        catch (Exception ex)
        {
            // Log error and return view with empty data
            ViewBag.ErrorMessage = $"Lỗi khi tải dữ liệu: {ex.Message}";
            ViewBag.UsersWithRoles = new List<object>();
        return View("~/Areas/Admin/Views/Components/Account.cshtml");
        }
    }

    // GET: Admin/Account/AccountCreate
    public async Task<IActionResult> AccountCreate()
    {
        ViewBag.Roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        var user = new ApplicationUser { IsActive = true, EmailConfirmed = true };
        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
    }

    // POST: Admin/Account/AccountCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountCreate([Bind("UserName,Email,FullName,IsActive")] ApplicationUser user, string password, string role)
    {
        if (ModelState.IsValid)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Password", "Mật khẩu là bắt buộc.");
            }
            else if (password.Length < 6)
            {
                ModelState.AddModelError("Password", "Mật khẩu phải có ít nhất 6 ký tự.");
            }

            if (ModelState.IsValid)
            {
                user.EmailConfirmed = true;
                user.CreatedDate = DateTime.Now;
                user.UserName = user.Email; // Use email as username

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

                    TempData["SuccessMessage"] = "Tài khoản đã được tạo thành công!";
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

        ViewBag.Roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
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
        ViewBag.CurrentRole = userRoles.FirstOrDefault();
        ViewBag.Roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();

        return View("~/Areas/Admin/Views/Components/AccountForm.cshtml", user);
    }

    // POST: Admin/Account/AccountEdit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccountEdit(string id, [Bind("Id,UserName,Email,FullName,IsActive,CreatedDate")] ApplicationUser user, string? password, string? role)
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
                        ModelState.AddModelError("Password", "Mật khẩu phải có ít nhất 6 ký tự.");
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
                        var currentRoles = await _userManager.GetRolesAsync(existingUser);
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

                    TempData["SuccessMessage"] = "Tài khoản đã được cập nhật thành công!";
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
                ModelState.AddModelError(string.Empty, $"Có lỗi xảy ra: {ex.Message}");
            }
        }

        ViewBag.CurrentRole = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
        ViewBag.Roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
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
                TempData["ErrorMessage"] = "Bạn không thể xóa tài khoản của chính mình!";
                return RedirectToAction(nameof(AccountList));
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Tài khoản đã được xóa thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi xóa tài khoản: " + string.Join(", ", result.Errors.Select(e => e.Description));
            }
        }

        return RedirectToAction(nameof(AccountList));
    }
}

