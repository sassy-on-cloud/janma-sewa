using JanmaSewa.Data;
using JanmaSewa.Models;
using JanmaSewa.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JanmaSewa.Controllers;

[Authorize(Roles = RoleNames.Citizen)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class CitizenController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        SetCitizenArea();
        var citizen = await GetCitizenAsync();
        var applications = dbContext.BirthApplications
            .Where(application => application.CitizenId == citizen.Id);
        var countsByStatus = await applications
            .GroupBy(application => application.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count);

        var model = new CitizenDashboardViewModel
        {
            CitizenName = citizen.FullName,
            TotalApplications = countsByStatus.Values.Sum(),
            SubmittedApplications = CountFor(ApplicationStatus.Submitted),
            ApplicationsUnderReview = CountFor(ApplicationStatus.UnderReview),
            ApprovedApplications = CountFor(ApplicationStatus.Approved),
            ApplicationsRequiringCorrections = CountFor(ApplicationStatus.CorrectionRequired),
            UnreadNotifications = await dbContext.CitizenNotifications.CountAsync(
                notification => notification.CitizenId == citizen.Id && notification.ReadAtUtc == null),
            RecentApplications = await applications
                .OrderByDescending(application => application.CreatedAtUtc)
                .Take(5)
                .ToListAsync()
        };

        return View(model);

        int CountFor(ApplicationStatus status)
        {
            return countsByStatus.TryGetValue(status, out var count) ? count : 0;
        }
    }

    public IActionResult Applications()
    {
        return RedirectToAction("Index", "BirthApplications");
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        SetCitizenArea();
        return View(await GetCitizenAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Notifications()
    {
        SetCitizenArea();
        var citizenId = userManager.GetUserId(User)
            ?? throw new InvalidOperationException("The authenticated citizen account has no user identifier.");
        var notifications = await dbContext.CitizenNotifications
            .Where(notification => notification.CitizenId == citizenId)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .ToListAsync();
        ViewData["UnreadNotifications"] = notifications.Count(notification => notification.ReadAtUtc is null);

        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(Guid id)
    {
        var citizenId = userManager.GetUserId(User)
            ?? throw new InvalidOperationException("The authenticated citizen account has no user identifier.");
        var notification = await dbContext.CitizenNotifications
            .SingleOrDefaultAsync(item => item.Id == id && item.CitizenId == citizenId);

        if (notification is null)
        {
            return NotFound();
        }

        notification.ReadAtUtc ??= DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Notifications));
    }

    private async Task<ApplicationUser> GetCitizenAsync()
    {
        return await userManager.GetUserAsync(User)
            ?? throw new InvalidOperationException("The authenticated citizen account could not be found.");
    }

    private void SetCitizenArea()
    {
        ViewData["ShowCitizenSidebar"] = true;
    }
}
