using JanmaSewa.Data;
using JanmaSewa.Models;
using JanmaSewa.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JanmaSewa.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class AdministratorController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        SetAdministratorArea();
        var applications = dbContext.BirthApplications.AsNoTracking();
        var groupedStatuses = await applications
            .GroupBy(application => application.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);
        var totalApplications = groupedStatuses.Values.Sum();
        var statuses = Enum.GetValues<ApplicationStatus>()
            .Select(status =>
            {
                var count = groupedStatuses.TryGetValue(status, out var value) ? value : 0;
                return new ApplicationStatusSummaryViewModel
                {
                    Status = status,
                    Count = count,
                    Percentage = totalApplications == 0
                        ? 0
                        : (int)Math.Round(count * 100d / totalApplications)
                };
            })
            .ToList();

        var currentMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var firstMonth = currentMonth.AddMonths(-5);
        var monthlyCounts = await applications
            .Where(application => application.SubmittedAtUtc >= firstMonth)
            .GroupBy(application => new
            {
                Year = application.SubmittedAtUtc!.Value.Year,
                Month = application.SubmittedAtUtc.Value.Month
            })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);
        var monthlyLookup = monthlyCounts.ToDictionary(
            item => (item.Year, item.Month),
            item => item.Count);
        var receivedByMonth = Enumerable.Range(0, 6)
            .Select(offset => firstMonth.AddMonths(offset))
            .Select(month => new ApplicationMonthSummaryViewModel
            {
                Label = month.ToString("MMM yyyy"),
                Count = monthlyLookup.TryGetValue((month.Year, month.Month), out var count) ? count : 0
            })
            .ToList();

        var model = new AdministratorDashboardViewModel
        {
            TotalApplications = totalApplications,
            NewSubmissions = CountFor(ApplicationStatus.Submitted),
            PendingReviews = CountFor(ApplicationStatus.Submitted) + CountFor(ApplicationStatus.UnderReview),
            UnderReview = CountFor(ApplicationStatus.UnderReview),
            CorrectionRequired = CountFor(ApplicationStatus.CorrectionRequired),
            Approved = CountFor(ApplicationStatus.Approved),
            Rejected = CountFor(ApplicationStatus.Rejected),
            CertificatesIssued = await applications.CountAsync(
                application => application.CertificateIssuedAtUtc != null,
                cancellationToken),
            ApplicationsByStatus = statuses,
            ApplicationsByMonth = receivedByMonth
        };

        return View(model);

        int CountFor(ApplicationStatus status)
        {
            return groupedStatuses.TryGetValue(status, out var count) ? count : 0;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        SetAdministratorArea();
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
                Role = roles.FirstOrDefault() ?? string.Empty,
                AssignedMunicipality = user.AssignedMunicipality,
                AssignedWardNumber = user.AssignedWardNumber,
                IsCurrentUser = user.Id == userManager.GetUserId(User)
            });
        }

        return View(new AdministratorUsersViewModel { Users = rows });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(AdministratorChangeRoleViewModel model)
    {
        if (!ModelState.IsValid
            || !RoleNames.All.Contains(model.Role, StringComparer.Ordinal))
        {
            TempData["Error"] = "Select a valid role and enter valid ward assignment details.";
            return RedirectToAction(nameof(Users));
        }

        if (model.Role == RoleNames.WardOfficial
            && (string.IsNullOrWhiteSpace(model.AssignedMunicipality)
                || model.AssignedWardNumber is null))
        {
            TempData["Error"] = "WardOfficial accounts require an assigned municipality and ward number.";
            return RedirectToAction(nameof(Users));
        }

        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            TempData["Error"] = "The selected account could not be found.";
            return RedirectToAction(nameof(Users));
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (user.Id == userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot change your own account role.";
            return RedirectToAction(nameof(Users));
        }

        if (currentRoles.Contains(RoleNames.Administrator)
            && model.Role != RoleNames.Administrator)
        {
            var administrators = await userManager.GetUsersInRoleAsync(RoleNames.Administrator);
            if (administrators.Count <= 1)
            {
                TempData["Error"] = "The last Administrator account cannot be demoted.";
                return RedirectToAction(nameof(Users));
            }
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        user.AssignedMunicipality = model.Role == RoleNames.WardOfficial
            ? model.AssignedMunicipality!.Trim()
            : null;
        user.AssignedWardNumber = model.Role == RoleNames.WardOfficial
            ? model.AssignedWardNumber
            : null;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            TempData["Error"] = "The account details could not be updated. Please try again.";
            return RedirectToAction(nameof(Users));
        }

        var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded)
        {
            TempData["Error"] = "The account role could not be updated. Please try again.";
            return RedirectToAction(nameof(Users));
        }

        var addResult = await userManager.AddToRoleAsync(user, model.Role);
        if (!addResult.Succeeded)
        {
            TempData["Error"] = "The account role could not be updated. Please try again.";
            return RedirectToAction(nameof(Users));
        }

        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            TempData["Error"] = "The account role could not be updated. Please try again.";
            return RedirectToAction(nameof(Users));
        }

        await transaction.CommitAsync();
        TempData["Success"] = "The account role and ward assignment were updated.";
        return RedirectToAction(nameof(Users));
    }

    private void SetAdministratorArea()
    {
        ViewData["ShowAdministratorSidebar"] = true;
    }
}
