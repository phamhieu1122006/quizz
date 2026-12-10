using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using quizz.Data;
using quizz.Models;

namespace quizz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, string? role)
    {
        var users = await _context.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
        var list = new List<(ApplicationUser User, string Role, bool IsLocked)>();

        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var userRole = roles.FirstOrDefault() ?? "Student";
            var isLocked = await _userManager.IsLockedOutAsync(u);

            if (!string.IsNullOrWhiteSpace(search) &&
                !u.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) &&
                !(u.Email ?? "").Contains(search, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!string.IsNullOrWhiteSpace(role) && !string.Equals(userRole, role, StringComparison.OrdinalIgnoreCase))
                continue;

            list.Add((u, userRole, isLocked));
        }

        ViewBag.Search = search;
        ViewBag.SelectedRole = role;
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user != null)
        {
            user.IsApproved = true;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = $"Đã duyệt tài khoản {user.FullName}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user != null)
        {
            if (await _userManager.IsLockedOutAsync(user))
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                TempData["Success"] = $"Đã mở khóa tài khoản {user.FullName}.";
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
                TempData["Success"] = $"Đã khóa tài khoản {user.FullName}.";
            }
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string id, string newRole)
    {
        var allowed = new[] { "Admin", "Teacher", "Student" };
        if (!allowed.Contains(newRole)) return RedirectToAction(nameof(Index));

        var user = await _userManager.FindByIdAsync(id);
        if (user != null)
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, newRole);
            TempData["Success"] = $"Đã cập nhật vai trò {user.FullName} thành {newRole}.";
        }
        return RedirectToAction(nameof(Index));
    }
}
