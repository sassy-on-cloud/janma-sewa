using JanmaSewa.Data;
using JanmaSewa.Models;
using JanmaSewa.Services;
using JanmaSewa.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JanmaSewa.Controllers;

[Authorize(Roles = RoleNames.Citizen)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class BirthApplicationsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    DocumentStorageService documentStorage,
    ILogger<BirthApplicationsController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        var citizenId = GetCitizenId();
        var applications = await dbContext.BirthApplications
            .Where(application => application.CitizenId == citizenId)
            .OrderByDescending(application => application.CreatedAtUtc)
            .ToListAsync();

        return View(applications);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new BirthApplicationFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(22 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 22 * 1024 * 1024)]
    public async Task<IActionResult> Create(
        BirthApplicationFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var documentErrors = await documentStorage.ValidateAsync(model, cancellationToken);
        foreach (var error in documentErrors)
        {
            ModelState.AddModelError(error.FieldName, error.Error);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var applicationId = Guid.NewGuid();
        IReadOnlyList<UploadedDocument> documents;
        try
        {
            documents = await documentStorage.StoreAsync(applicationId, model, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "Could not store supporting documents for a new birth application.");
            ModelState.AddModelError(string.Empty, "We could not save the selected documents. Please try again.");
            return View(model);
        }

        var citizenId = GetCitizenId();
        var now = DateTime.UtcNow;
        var application = new BirthApplication
        {
            Id = applicationId,
            CitizenId = citizenId,
            ChildFullName = model.ChildFullName.Trim(),
            DateOfBirth = model.DateOfBirth!.Value,
            Gender = model.Gender!.Value,
            BirthType = model.BirthType!.Value,
            PlaceOfBirth = model.PlaceOfBirth.Trim(),
            HealthInstitutionName = NormalizeOptional(model.HealthInstitutionName),
            FatherFullName = model.FatherFullName.Trim(),
            FatherCitizenshipNumber = model.FatherCitizenshipNumber.Trim(),
            FatherPhoneNumber = model.FatherPhoneNumber.Trim(),
            FatherPermanentAddress = model.FatherPermanentAddress.Trim(),
            MotherFullName = model.MotherFullName.Trim(),
            MotherCitizenshipNumber = model.MotherCitizenshipNumber.Trim(),
            MotherPhoneNumber = model.MotherPhoneNumber.Trim(),
            MotherPermanentAddress = model.MotherPermanentAddress.Trim(),
            Municipality = model.Municipality.Trim(),
            WardNumber = model.WardNumber!.Value,
            ApplicantRelationship = model.ApplicantRelationship!.Value,
            ApplicantPhoneNumber = model.ApplicantPhoneNumber.Trim(),
            ApplicantEmail = model.ApplicantEmail.Trim(),
            CurrentAddress = model.CurrentAddress.Trim(),
            Status = ApplicationStatus.Draft,
            CreatedAtUtc = now,
            UploadedDocuments = documents.ToList()
        };
        application.StatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            PreviousStatus = null,
            Status = ApplicationStatus.Draft,
            ChangedByUserId = citizenId,
            ChangedAtUtc = now,
            Note = "Application draft created."
        });

        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            dbContext.BirthApplications.Add(application);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            documentStorage.TryDeleteApplicationFiles(applicationId);
            throw;
        }

        return RedirectToAction(nameof(Review), new { id = application.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Review(Guid id)
    {
        var application = await GetOwnedApplicationAsync(id, includeDocuments: true);
        if (application is null || application.Status != ApplicationStatus.Draft)
        {
            return NotFound();
        }

        return View(application);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        var application = await GetOwnedApplicationAsync(id);
        if (application is null)
        {
            return NotFound();
        }

        if (application.Status != ApplicationStatus.Draft)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        var now = DateTime.UtcNow;
        application.ReferenceNumber = $"JS-{now:yyyyMMdd}-{Guid.NewGuid():N}".ToUpperInvariant();
        application.Status = ApplicationStatus.Submitted;
        application.SubmittedAtUtc = now;
        dbContext.ApplicationStatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            BirthApplicationId = application.Id,
            PreviousStatus = ApplicationStatus.Draft,
            Status = ApplicationStatus.Submitted,
            ChangedByUserId = GetCitizenId(),
            ChangedAtUtc = now,
            Note = "Application submitted by citizen."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Confirmation), new { id = application.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(Guid id)
    {
        var application = await GetOwnedApplicationAsync(id);
        if (application is null
            || application.Status == ApplicationStatus.Draft
            || string.IsNullOrEmpty(application.ReferenceNumber))
        {
            return NotFound();
        }

        return View(application);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var application = await GetOwnedApplicationAsync(id, includeDocuments: true, includeHistory: true);
        return application is null ? NotFound() : View(application);
    }

    private async Task<BirthApplication?> GetOwnedApplicationAsync(
        Guid id,
        bool includeDocuments = false,
        bool includeHistory = false)
    {
        IQueryable<BirthApplication> query = dbContext.BirthApplications
            .Where(application => application.Id == id && application.CitizenId == GetCitizenId());

        if (includeDocuments)
        {
            query = query.Include(application => application.UploadedDocuments);
        }

        if (includeHistory)
        {
            query = query.Include(application => application.StatusHistory);
        }

        return await query.SingleOrDefaultAsync();
    }

    private string GetCitizenId()
    {
        return userManager.GetUserId(User)
            ?? throw new InvalidOperationException("The authenticated citizen account has no user identifier.");
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
