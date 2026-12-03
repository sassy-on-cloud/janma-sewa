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
    CitizenNotificationService notificationService,
    ILogger<BirthApplicationsController> logger) : Controller
{
    public async Task<IActionResult> Index(
        string? search,
        ApplicationStatus? status,
        int page = 1)
    {
        SetCitizenArea();
        var citizenId = GetCitizenId();
        var query = dbContext.BirthApplications
            .Where(application => application.CitizenId == citizenId);

        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search is not null)
        {
            query = query.Where(application =>
                application.ChildFullName.Contains(search)
                || (application.ReferenceNumber != null && application.ReferenceNumber.Contains(search)));
        }

        if (status.HasValue && Enum.IsDefined(status.Value))
        {
            query = query.Where(application => application.Status == status.Value);
        }

        const int pageSize = 10;
        var totalApplications = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalApplications / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var applications = await query
            .Include(application => application.StatusHistory)
            .OrderByDescending(application => application.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return View(new MyApplicationsViewModel
        {
            Search = search,
            Status = status,
            Page = page,
            TotalPages = totalPages,
            TotalApplications = totalApplications,
            Applications = applications.Select(application => new ApplicationListItemViewModel
            {
                Id = application.Id,
                ReferenceNumber = application.ReferenceNumber,
                ChildFullName = application.ChildFullName,
                SubmittedAtUtc = application.SubmittedAtUtc,
                Status = application.Status,
                LastUpdatedAtUtc = application.StatusHistory.Count == 0
                    ? application.CreatedAtUtc
                    : application.StatusHistory.Max(history => history.ChangedAtUtc)
            }).ToList()
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        SetFormViewData(nameof(Create), "New birth application");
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
        if (!await ValidateFormAsync(model, cancellationToken))
        {
            return FormView(model, nameof(Create), "New birth application");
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
            return FormView(model, nameof(Create), "New birth application");
        }

        var citizenId = GetCitizenId();
        var now = DateTime.UtcNow;
        var application = new BirthApplication
        {
            Id = applicationId,
            CitizenId = citizenId,
            Status = ApplicationStatus.Draft,
            CreatedAtUtc = now,
            UploadedDocuments = documents.ToList()
        };
        ApplyFormValues(application, model);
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
    public async Task<IActionResult> Edit(Guid id)
    {
        SetCitizenArea();
        var application = await GetOwnedApplicationAsync(id, includeDocuments: true, includeHistory: true);
        if (application is null)
        {
            return NotFound();
        }

        if (!CanEdit(application.Status))
        {
            return Forbid();
        }

        SetFormViewData(nameof(Edit), "Edit birth application", application.UploadedDocuments, id);
        return View("Create", ToFormViewModel(application));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(22 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 22 * 1024 * 1024)]
    public async Task<IActionResult> Edit(
        Guid id,
        BirthApplicationFormViewModel model,
        CancellationToken cancellationToken)
    {
        SetCitizenArea();
        var application = await GetOwnedApplicationAsync(id, includeDocuments: true);
        if (application is null)
        {
            return NotFound();
        }

        if (!CanEdit(application.Status))
        {
            return Forbid();
        }

        if (!await ValidateFormAsync(model, cancellationToken))
        {
            return FormView(model, nameof(Edit), "Edit birth application", application.UploadedDocuments, id);
        }

        var replaceDocuments = documentStorage.HasSelectedFiles(model);
        IReadOnlyList<UploadedDocument> replacementDocuments = [];
        if (replaceDocuments)
        {
            try
            {
                replacementDocuments = await documentStorage.StoreAsync(id, model, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogError(exception, "Could not store replacement documents for birth application {ApplicationId}.", id);
                ModelState.AddModelError(string.Empty, "We could not save the selected documents. Please try again.");
                return FormView(model, nameof(Edit), "Edit birth application", application.UploadedDocuments, id);
            }
        }

        var oldFileNames = replaceDocuments
            ? application.UploadedDocuments.Select(document => document.StoredFileName).ToArray()
            : [];
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            ApplyFormValues(application, model);
            if (replaceDocuments)
            {
                dbContext.UploadedDocuments.RemoveRange(application.UploadedDocuments);
                dbContext.UploadedDocuments.AddRange(replacementDocuments);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (replaceDocuments)
            {
                documentStorage.TryDeleteStoredFiles(
                    id,
                    replacementDocuments.Select(document => document.StoredFileName));
            }

            TempData["Error"] = "This application changed while you were editing it. Review the latest details and try again.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch
        {
            if (replaceDocuments)
            {
                documentStorage.TryDeleteStoredFiles(
                    id,
                    replacementDocuments.Select(document => document.StoredFileName));
            }

            throw;
        }

        if (replaceDocuments)
        {
            documentStorage.TryDeleteStoredFiles(id, oldFileNames);
        }

        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Review(Guid id)
    {
        SetCitizenArea();
        var application = await GetOwnedApplicationAsync(id, includeDocuments: true, includeHistory: true);
        if (application is null || !CanEdit(application.Status))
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

        if (!CanEdit(application.Status))
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        var now = DateTime.UtcNow;
        var previousStatus = application.Status;
        var newStatus = previousStatus == ApplicationStatus.CorrectionRequired
            ? ApplicationStatus.UnderReview
            : ApplicationStatus.Submitted;
        application.ReferenceNumber ??= $"JS-{now:yyyyMMdd}-{Guid.NewGuid():N}".ToUpperInvariant();
        application.Status = newStatus;
        application.SubmittedAtUtc = now;
        dbContext.ApplicationStatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            BirthApplicationId = application.Id,
            PreviousStatus = previousStatus,
            Status = newStatus,
            ChangedByUserId = GetCitizenId(),
            ChangedAtUtc = now,
            Note = previousStatus == ApplicationStatus.CorrectionRequired
                ? "Application resubmitted by citizen after corrections; returned to review."
                : "Application submitted by citizen."
        });
        notificationService.AddStatusNotification(application, newStatus);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "This application was updated by another request. Review its current status before continuing.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Confirmation), new { id = application.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(Guid id)
    {
        SetCitizenArea();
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
        SetCitizenArea();
        var application = await GetOwnedApplicationAsync(
            id,
            includeDocuments: true,
            includeHistory: true,
            includeCertificate: true);
        return application is null ? NotFound() : View(application);
    }

    [HttpGet]
    public async Task<IActionResult> Track(string? referenceNumber)
    {
        SetCitizenArea();
        var model = new ApplicationTrackingViewModel
        {
            ReferenceNumber = referenceNumber?.Trim() ?? string.Empty,
            SearchPerformed = !string.IsNullOrWhiteSpace(referenceNumber)
        };

        if (!model.SearchPerformed)
        {
            return View(model);
        }

        var normalizedReference = model.ReferenceNumber.ToUpperInvariant();
        model.Application = await dbContext.BirthApplications
            .Where(application =>
                application.CitizenId == GetCitizenId()
                && application.ReferenceNumber == normalizedReference)
            .Include(application => application.StatusHistory)
            .SingleOrDefaultAsync();

        return View(model);
    }

    private async Task<BirthApplication?> GetOwnedApplicationAsync(
        Guid id,
        bool includeDocuments = false,
        bool includeHistory = false,
        bool includeCertificate = false)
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

        if (includeCertificate)
        {
            query = query.Include(application => application.Certificate);
        }

        return await query.SingleOrDefaultAsync();
    }

    private async Task<bool> ValidateFormAsync(
        BirthApplicationFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return false;
        }

        var documentErrors = await documentStorage.ValidateAsync(model, cancellationToken);
        foreach (var error in documentErrors)
        {
            ModelState.AddModelError(error.FieldName, error.Error);
        }

        return ModelState.IsValid;
    }

    private IActionResult FormView(
        BirthApplicationFormViewModel model,
        string action,
        string title,
        IEnumerable<UploadedDocument>? existingDocuments = null,
        Guid? applicationId = null)
    {
        SetFormViewData(action, title, existingDocuments, applicationId);
        return View("Create", model);
    }

    private void SetFormViewData(
        string action,
        string title,
        IEnumerable<UploadedDocument>? existingDocuments = null,
        Guid? applicationId = null)
    {
        SetCitizenArea();
        ViewData["FormAction"] = action;
        ViewData["ApplicationFormTitle"] = title;
        ViewData["ExistingDocuments"] = existingDocuments?.ToList() ?? [];
        ViewData["ApplicationId"] = applicationId;
    }

    private static bool CanEdit(ApplicationStatus status)
    {
        return status is ApplicationStatus.Draft or ApplicationStatus.CorrectionRequired;
    }

    private static BirthApplicationFormViewModel ToFormViewModel(BirthApplication application)
    {
        return new BirthApplicationFormViewModel
        {
            ChildFullName = application.ChildFullName,
            DateOfBirth = application.DateOfBirth,
            Gender = application.Gender,
            BirthType = application.BirthType,
            PlaceOfBirth = application.PlaceOfBirth,
            HealthInstitutionName = application.HealthInstitutionName,
            FatherFullName = application.FatherFullName,
            FatherCitizenshipNumber = application.FatherCitizenshipNumber,
            FatherPhoneNumber = application.FatherPhoneNumber,
            FatherPermanentAddress = application.FatherPermanentAddress,
            MotherFullName = application.MotherFullName,
            MotherCitizenshipNumber = application.MotherCitizenshipNumber,
            MotherPhoneNumber = application.MotherPhoneNumber,
            MotherPermanentAddress = application.MotherPermanentAddress,
            Municipality = application.Municipality,
            WardNumber = application.WardNumber,
            ApplicantRelationship = application.ApplicantRelationship,
            ApplicantPhoneNumber = application.ApplicantPhoneNumber,
            ApplicantEmail = application.ApplicantEmail,
            CurrentAddress = application.CurrentAddress
        };
    }

    private static void ApplyFormValues(BirthApplication application, BirthApplicationFormViewModel model)
    {
        application.ChildFullName = model.ChildFullName.Trim();
        application.DateOfBirth = model.DateOfBirth!.Value;
        application.Gender = model.Gender!.Value;
        application.BirthType = model.BirthType!.Value;
        application.PlaceOfBirth = model.PlaceOfBirth.Trim();
        application.HealthInstitutionName = NormalizeOptional(model.HealthInstitutionName);
        application.FatherFullName = model.FatherFullName.Trim();
        application.FatherCitizenshipNumber = model.FatherCitizenshipNumber.Trim();
        application.FatherPhoneNumber = model.FatherPhoneNumber.Trim();
        application.FatherPermanentAddress = model.FatherPermanentAddress.Trim();
        application.MotherFullName = model.MotherFullName.Trim();
        application.MotherCitizenshipNumber = model.MotherCitizenshipNumber.Trim();
        application.MotherPhoneNumber = model.MotherPhoneNumber.Trim();
        application.MotherPermanentAddress = model.MotherPermanentAddress.Trim();
        application.Municipality = model.Municipality.Trim();
        application.WardNumber = model.WardNumber!.Value;
        application.ApplicantRelationship = model.ApplicantRelationship!.Value;
        application.ApplicantPhoneNumber = model.ApplicantPhoneNumber.Trim();
        application.ApplicantEmail = model.ApplicantEmail.Trim();
        application.CurrentAddress = model.CurrentAddress.Trim();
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

    private void SetCitizenArea()
    {
        ViewData["ShowCitizenSidebar"] = true;
    }
}
