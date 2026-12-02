using JanmaSewa.Data;
using JanmaSewa.Models;
using JanmaSewa.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JanmaSewa.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdministratorController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext) : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> Users()
    {
        var users = await userManager.Users
            .OrderBy(user => user.FullName)
            .ToListAsync();
        var rows = new List<AdministratorUserRowViewModel>(users.Count);

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            rows.Add(new AdministratorUserRowViewModel
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = roles.FirstOrDefault() ?? string.Empty
            });
        }

        return View(new AdministratorUsersViewModel { Users = rows });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string? userId, string? role)
    {
        if (string.IsNullOrWhiteSpace(userId)
            || string.IsNullOrWhiteSpace(role)
            || !RoleNames.All.Contains(role, StringComparer.Ordinal))
        {
            TempData["Error"] = "Select a valid role.";
            return RedirectToAction(nameof(Users));
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            TempData["Error"] = "The selected account could not be found.";
            return RedirectToAction(nameof(Users));
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var isAdministrator = currentRoles.Contains(RoleNames.Administrator);
        var isChangingOwnRole = user.Id == userManager.GetUserId(User);

        if (isChangingOwnRole && role != RoleNames.Administrator)
        {
            TempData["Error"] = "You cannot remove your own Administrator role.";
            return RedirectToAction(nameof(Users));
        }

        if (isAdministrator && role != RoleNames.Administrator)
        {
            var administrators = await userManager.GetUsersInRoleAsync(RoleNames.Administrator);
            if (administrators.Count <= 1)
            {
                TempData["Error"] = "The last Administrator account cannot be demoted.";
                return RedirectToAction(nameof(Users));
            }
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded)
        {
            TempData["Error"] = "The account role could not be updated. Please try again.";
            return RedirectToAction(nameof(Users));
        }

        var addResult = await userManager.AddToRoleAsync(user, role);
        if (!addResult.Succeeded)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "The account role could not be updated. Please try again.";
            return RedirectToAction(nameof(Users));
        }

        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "The account role could not be updated. Please try again.";
            return RedirectToAction(nameof(Users));
        }

        await transaction.CommitAsync();
        TempData["Success"] = "The account role was updated.";
        return RedirectToAction(nameof(Users));
    }
}
