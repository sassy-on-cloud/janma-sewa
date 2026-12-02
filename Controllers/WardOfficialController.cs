using JanmaSewa.Data;
using JanmaSewa.Models;
using JanmaSewa.Services;
using JanmaSewa.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JanmaSewa.Controllers;

[Authorize(Roles = RoleNames.WardOfficial)]
public class WardOfficialController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    DocumentStorageService documentStorage,
    CitizenNotificationService notificationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        SetWardOfficialArea();
        var official = await GetOfficialAsync();
        var model = new WardOfficialDashboardViewModel
        {
            Municipality = official.AssignedMunicipality,
            WardNumber = official.AssignedWardNumber
        };

        if (!HasAssignment(official))
        {
            return View(model);
        }

        var applications = CreateWardQuery(official).AsNoTracking();
        var countsByStatus = await applications
            .GroupBy(application => application.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);
        var recentApplications = await applications
            .Where(application => application.SubmittedAtUtc != null)
            .OrderByDescending(application => application.SubmittedAtUtc)
            .Take(5)
            .Select(application => new WardApplicationRowViewModel
            {
                Id = application.Id,
                ApplicationNumber = application.ReferenceNumber ?? "Reference pending",
                ChildName = application.ChildFullName,
                ApplicantName = application.Citizen.FullName,
                SubmittedAtUtc = application.SubmittedAtUtc!.Value,
                Municipality = application.Municipality,
                WardNumber = application.WardNumber,
                Status = application.Status
            })
            .ToListAsync(cancellationToken);

        model = new WardOfficialDashboardViewModel
        {
            Municipality = official.AssignedMunicipality,
            WardNumber = official.AssignedWardNumber,
            TotalApplications = countsByStatus.Values.Sum(),
            NewSubmissions = CountFor(ApplicationStatus.Submitted),
            UnderReview = CountFor(ApplicationStatus.UnderReview),
            CorrectionRequired = CountFor(ApplicationStatus.CorrectionRequired),
            Approved = CountFor(ApplicationStatus.Approved),
            Rejected = CountFor(ApplicationStatus.Rejected),
            RecentApplications = recentApplications
        };
        return View(model);

        int CountFor(ApplicationStatus status)
        {
            return countsByStatus.TryGetValue(status, out var count) ? count : 0;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Applications(
        string? search,
        ApplicationStatus? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? sort,
        bool descending = true,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        SetWardOfficialArea();
        var official = await GetOfficialAsync();
        var model = new WardApplicationQueueViewModel
        {
            Municipality = official.AssignedMunicipality ?? string.Empty,
            WardNumber = official.AssignedWardNumber ?? 0,
            Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            Status = status,
            FromDate = fromDate,
            ToDate = toDate,
            Sort = NormalizeSort(sort),
            Descending = descending
        };

        if (!HasAssignment(official))
        {
            return View(model);
        }

        string? filterError = null;
        if (!ModelState.IsValid)
        {
            filterError = "One or more filters were invalid. Review the values and try again.";
        }

        if (status.HasValue && !Enum.IsDefined(status.Value))
        {
            status = null;
            filterError = "The selected application status is not valid.";
        }

        var query = CreateWardQuery(official)
            .Where(application => application.SubmittedAtUtc != null);

        if (model.Search is { Length: > 120 })
        {
            model = new WardApplicationQueueViewModel
            {
                Municipality = official.AssignedMunicipality!,
                WardNumber = official.AssignedWardNumber!.Value,
                Search = model.Search[..120],
                Status = status,
                FromDate = fromDate,
                ToDate = toDate,
                Sort = model.Sort,
                Descending = descending,
                FilterError = "Search text was limited to 120 characters."
            };
        }

        if (model.Search is { Length: > 0 } searchTerm)
        {
            query = query.Where(application =>
                application.ChildFullName.Contains(searchTerm)
                || (application.ReferenceNumber != null && application.ReferenceNumber.Contains(searchTerm))
                || application.Citizen.FullName.Contains(searchTerm));
        }

        if (status.HasValue)
        {
            query = query.Where(application => application.Status == status.Value);
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
        {
            filterError = "The start date must be on or before the end date.";
        }
        else
        {
            if (fromDate.HasValue)
            {
                var start = DateTime.SpecifyKind(fromDate.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
                query = query.Where(application => application.SubmittedAtUtc >= start);
            }

            if (toDate.HasValue && toDate.Value < DateOnly.MaxValue)
            {
                var endExclusive = DateTime.SpecifyKind(
                    toDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue),
                    DateTimeKind.Utc);
                query = query.Where(application => application.SubmittedAtUtc < endExclusive);
            }
        }

        var totalApplications = await query.CountAsync(cancellationToken);
        const int pageSize = 15;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalApplications / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        var orderedQuery = ApplySort(query, model.Sort, descending);
        var applications = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(application => new WardApplicationRowViewModel
            {
                Id = application.Id,
                ApplicationNumber = application.ReferenceNumber ?? "Reference pending",
                ChildName = application.ChildFullName,
                ApplicantName = application.Citizen.FullName,
                SubmittedAtUtc = application.SubmittedAtUtc!.Value,
                Municipality = application.Municipality,
                WardNumber = application.WardNumber,
                Status = application.Status
            })
            .ToListAsync(cancellationToken);

        model = new WardApplicationQueueViewModel
        {
            Municipality = official.AssignedMunicipality!,
            WardNumber = official.AssignedWardNumber!.Value,
            Search = model.Search,
            Status = status,
            FromDate = fromDate,
            ToDate = toDate,
            Sort = model.Sort,
            Descending = descending,
            Page = page,
            TotalPages = totalPages,
            TotalApplications = totalApplications,
            FilterError = filterError ?? model.FilterError,
            Applications = applications
        };
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Review(Guid id, CancellationToken cancellationToken)
    {
        SetWardOfficialArea();
        var application = await GetAssignedApplicationAsync(
            id,
            includeCitizen: true,
            includeDocuments: true,
            includeHistory: true,
            includeReviewNotes: true,
            cancellationToken);
        if (application is null)
        {
            return NotFound();
        }

        var official = await GetOfficialAsync();
        return View(new WardApplicationReviewViewModel
        {
            Application = application,
            ReviewNotes = application.ReviewNotes.OrderByDescending(note => note.CreatedAtUtc).ToList(),
            Municipality = official.AssignedMunicipality!,
            WardNumber = official.AssignedWardNumber!.Value
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> StartReview(Guid id, string? note, CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(
            id,
            ApplicationStatus.Submitted,
            ApplicationStatus.UnderReview,
            note,
            reasonRequired: false,
            cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> RequestCorrection(Guid id, string? reason, CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(
            id,
            ApplicationStatus.UnderReview,
            ApplicationStatus.CorrectionRequired,
            reason,
            reasonRequired: true,
            cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(Guid id, string? note, CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(
            id,
            ApplicationStatus.UnderReview,
            ApplicationStatus.Approved,
            note,
            reasonRequired: false,
            cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(Guid id, string? reason, CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(
            id,
            ApplicationStatus.UnderReview,
            ApplicationStatus.Rejected,
            reason,
            reasonRequired: true,
            cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReviewNote(Guid id, string? note, CancellationToken cancellationToken)
    {
        var application = await GetAssignedApplicationAsync(id);
        if (application is null)
        {
            return NotFound();
        }

        if (application.Status != ApplicationStatus.UnderReview)
        {
            TempData["Error"] = "Review notes can only be added while an application is under review.";
            return RedirectToAction(nameof(Review), new { id });
        }

        if (string.IsNullOrWhiteSpace(note) || note.Trim().Length > 1000)
        {
            TempData["Error"] = "Enter a review note of up to 1,000 characters.";
            return RedirectToAction(nameof(Review), new { id });
        }

        dbContext.ApplicationReviewNotes.Add(new ApplicationReviewNote
        {
            Id = Guid.NewGuid(),
            BirthApplicationId = id,
            OfficialUserId = GetOfficialId(),
            Note = note.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "The internal review note was saved.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IssueCertificate(Guid id, CancellationToken cancellationToken)
    {
        var application = await GetAssignedApplicationAsync(id);
        if (application is null)
        {
            return NotFound();
        }

        if (application.Status != ApplicationStatus.Approved)
        {
            TempData["Error"] = "A certificate can only be issued for an approved application.";
            return RedirectToAction(nameof(Review), new { id });
        }

        if (application.CertificateIssuedAtUtc.HasValue)
        {
            TempData["Error"] = "A certificate has already been issued for this application.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var now = DateTime.UtcNow;
        application.CertificateNumber = $"JSC-{now:yyyyMMdd}-{Guid.NewGuid():N}".ToUpperInvariant();
        application.CertificateIssuedAtUtc = now;
        application.CertificateIssuedByUserId = GetOfficialId();
        notificationService.AddCertificateIssuedNotification(application);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "This application was updated by another request. Reload before issuing a certificate.";
            return RedirectToAction(nameof(Review), new { id });
        }

        TempData["Success"] = "The demonstration certificate was issued.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> ViewDocument(Guid id, CancellationToken cancellationToken)
    {
        return await SendDocumentAsync(id, download: false, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadDocument(Guid id, CancellationToken cancellationToken)
    {
        return await SendDocumentAsync(id, download: true, cancellationToken);
    }

    private async Task<IActionResult> ChangeStatusAsync(
        Guid id,
        ApplicationStatus expectedStatus,
        ApplicationStatus newStatus,
        string? note,
        bool reasonRequired,
        CancellationToken cancellationToken)
    {
        var application = await GetAssignedApplicationAsync(id);
        if (application is null)
        {
            return NotFound();
        }

        if (application.Status != expectedStatus)
        {
            TempData["Error"] = $"This action is not available while the application is {application.Status.ToDisplayName()}.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if ((reasonRequired && trimmedNote is null) || (trimmedNote?.Length > 300))
        {
            TempData["Error"] = reasonRequired
                ? "A reason of up to 300 characters is required for this decision."
                : "The note must be 300 characters or fewer.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var now = DateTime.UtcNow;
        var officialId = GetOfficialId();
        var previousStatus = application.Status;
        application.Status = newStatus;
        if (newStatus == ApplicationStatus.Approved)
        {
            application.ApprovedAtUtc = now;
            application.ApprovedByUserId = officialId;
        }

        dbContext.ApplicationStatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            BirthApplicationId = application.Id,
            PreviousStatus = previousStatus,
            Status = newStatus,
            ChangedByUserId = officialId,
            ChangedAtUtc = now,
            Note = trimmedNote
        });
        notificationService.AddStatusNotification(application, newStatus);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "This application was updated by another request. Reload it before making another decision.";
            return RedirectToAction(nameof(Review), new { id });
        }

        TempData["Success"] = $"Application status changed to {newStatus.ToDisplayName()}.";
        return RedirectToAction(nameof(Review), new { id });
    }

    private async Task<IActionResult> SendDocumentAsync(
        Guid documentId,
        bool download,
        CancellationToken cancellationToken)
    {
        var document = await dbContext.UploadedDocuments
            .AsNoTracking()
            .Include(item => item.BirthApplication)
            .SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken);
        var official = await GetOfficialAsync();
        if (document is null
            || !HasAssignment(official)
            || !IsInAssignedWard(document.BirthApplication, official))
        {
            return NotFound();
        }

        var path = documentStorage.GetStoredFilePath(document.BirthApplicationId, document);
        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (download)
        {
            var fileName = $"birth-document-{document.Id:N}{Path.GetExtension(document.StoredFileName)}";
            return PhysicalFile(path, document.ContentType, fileName);
        }

        return PhysicalFile(path, document.ContentType);
    }

    private async Task<BirthApplication?> GetAssignedApplicationAsync(
        Guid id,
        bool includeCitizen = false,
        bool includeDocuments = false,
        bool includeHistory = false,
        bool includeReviewNotes = false,
        CancellationToken cancellationToken = default)
    {
        var official = await GetOfficialAsync();
        if (!HasAssignment(official))
        {
            return null;
        }

        IQueryable<BirthApplication> query = CreateWardQuery(official)
            .Where(application => application.Id == id);
        if (includeCitizen)
        {
            query = query.Include(application => application.Citizen);
            query = query.Include(application => application.ApprovedByUser)
                .Include(application => application.CertificateIssuedByUser);
        }

        if (includeDocuments)
        {
            query = query.Include(application => application.UploadedDocuments);
        }

        if (includeHistory)
        {
            query = query.Include(application => application.StatusHistory)
                .ThenInclude(history => history.ChangedByUser);
        }

        if (includeReviewNotes)
        {
            query = query.Include(application => application.ReviewNotes)
                .ThenInclude(note => note.OfficialUser);
        }

        return await query.AsSplitQuery().SingleOrDefaultAsync(        cancellationToken: cancellationToken);
    }

    private IQueryable<BirthApplication> CreateWardQuery(ApplicationUser official)
    {
        var municipality = official.AssignedMunicipality?.Trim();
        var wardNumber = official.AssignedWardNumber;
        if (string.IsNullOrWhiteSpace(municipality) || !wardNumber.HasValue)
        {
            return dbContext.BirthApplications.Where(_ => false);
        }

        return dbContext.BirthApplications.Where(application =>
            EF.Functions.Collate(application.Municipality, "NOCASE") == municipality
            && application.WardNumber == wardNumber.Value
            && application.SubmittedAtUtc != null);
    }

    private async Task<ApplicationUser> GetOfficialAsync()
    {
        return await userManager.GetUserAsync(User)
            ?? throw new InvalidOperationException("The authenticated ward official account could not be found.");
    }

    private string GetOfficialId()
    {
        return userManager.GetUserId(User)
            ?? throw new InvalidOperationException("The authenticated ward official account has no user identifier.");
    }

    private static bool HasAssignment(ApplicationUser official)
    {
        return !string.IsNullOrWhiteSpace(official.AssignedMunicipality)
            && official.AssignedWardNumber.HasValue;
    }

    private static bool IsInAssignedWard(BirthApplication application, ApplicationUser official)
    {
        return HasAssignment(official)
            && application.SubmittedAtUtc.HasValue
            && string.Equals(
                application.Municipality,
                official.AssignedMunicipality!.Trim(),
                StringComparison.OrdinalIgnoreCase)
            && application.WardNumber == official.AssignedWardNumber;
    }

    private static string NormalizeSort(string? sort)
    {
        return sort is "application" or "child" or "applicant" or "submitted" or "ward" or "status"
            ? sort
            : "submitted";
    }

    private static IOrderedQueryable<BirthApplication> ApplySort(
        IQueryable<BirthApplication> query,
        string sort,
        bool descending)
    {
        return (sort, descending) switch
        {
            ("application", true) => query.OrderByDescending(application => application.ReferenceNumber).ThenBy(application => application.Id),
            ("application", false) => query.OrderBy(application => application.ReferenceNumber).ThenBy(application => application.Id),
            ("child", true) => query.OrderByDescending(application => application.ChildFullName).ThenBy(application => application.Id),
            ("child", false) => query.OrderBy(application => application.ChildFullName).ThenBy(application => application.Id),
            ("applicant", true) => query.OrderByDescending(application => application.Citizen.FullName).ThenBy(application => application.Id),
            ("applicant", false) => query.OrderBy(application => application.Citizen.FullName).ThenBy(application => application.Id),
            ("ward", true) => query.OrderByDescending(application => application.WardNumber).ThenBy(application => application.Id),
            ("ward", false) => query.OrderBy(application => application.WardNumber).ThenBy(application => application.Id),
            ("status", true) => query.OrderByDescending(application => application.Status).ThenBy(application => application.Id),
            ("status", false) => query.OrderBy(application => application.Status).ThenBy(application => application.Id),
            ("submitted", false) => query.OrderBy(application => application.SubmittedAtUtc).ThenBy(application => application.Id),
            _ => query.OrderByDescending(application => application.SubmittedAtUtc).ThenBy(application => application.Id)
        };
    }

    private void SetWardOfficialArea()
    {
        ViewData["ShowWardOfficialSidebar"] = true;
    }
}
