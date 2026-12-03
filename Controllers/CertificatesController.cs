using JanmaSewa.Data;
using JanmaSewa.Models;
using JanmaSewa.Services;
using JanmaSewa.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JanmaSewa.Controllers;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class CertificatesController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    CitizenNotificationService notificationService,
    CertificateDocumentService documentService,
    ILogger<CertificatesController> logger) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Verify(string? certificateNumber, CancellationToken cancellationToken)
    {
        var model = new CertificateVerificationViewModel
        {
            CertificateNumber = certificateNumber?.Trim().ToUpperInvariant()
        };
        if (string.IsNullOrWhiteSpace(model.CertificateNumber))
        {
            return View(model);
        }

        model.Result = CertificateVerificationResult.NotFound;
        if (model.CertificateNumber.Length > 48)
        {
            return View(model);
        }

        var certificate = await dbContext.Certificates
            .AsNoTracking()
            .Include(item => item.BirthApplication)
            .SingleOrDefaultAsync(
                item => item.CertificateNumber == model.CertificateNumber.ToUpperInvariant(),
                cancellationToken);
        if (certificate is null)
        {
            return View(model);
        }

        var application = certificate.BirthApplication;
        model.Result = certificate.Status == CertificateStatus.Valid
            ? CertificateVerificationResult.Valid
            : CertificateVerificationResult.Revoked;
        model.ChildName = GetPublicChildName(application.ChildFullName);
        model.RegistrationDateUtc = application.SubmittedAtUtc ?? application.CreatedAtUtc;
        model.Municipality = application.Municipality;
        model.WardNumber = application.WardNumber;
        model.IssuedAtUtc = certificate.IssuedAtUtc;
        model.RevokedAtUtc = certificate.RevokedAtUtc;
        return View(model);
    }

    [Authorize(Roles = RoleNames.Citizen)]
    [HttpGet]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        ViewData["ShowCitizenSidebar"] = true;
        var citizenId = GetUserId();
        var certificates = await dbContext.Certificates
            .AsNoTracking()
            .Where(certificate => certificate.BirthApplication.CitizenId == citizenId)
            .OrderByDescending(certificate => certificate.IssuedAtUtc)
            .Select(certificate => new CertificateListItemViewModel
            {
                Id = certificate.Id,
                CertificateNumber = certificate.CertificateNumber,
                ChildName = certificate.BirthApplication.ChildFullName,
                Municipality = certificate.BirthApplication.Municipality,
                WardNumber = certificate.BirthApplication.WardNumber,
                IssuedAtUtc = certificate.IssuedAtUtc,
                Status = certificate.Status
            })
            .ToListAsync(cancellationToken);

        return View(certificates);
    }

    [Authorize(Roles = RoleNames.WardOfficial + "," + RoleNames.Administrator)]
    [HttpGet]
    public async Task<IActionResult> Manage(CancellationToken cancellationToken)
    {
        var isAdministrator = User.IsInRole(RoleNames.Administrator);
        var model = new CertificateManagementViewModel { IsAdministrator = isAdministrator };
        IQueryable<BirthApplication> applications = dbContext.BirthApplications
            .AsNoTracking()
            .Where(application => application.SubmittedAtUtc != null);

        if (!isAdministrator)
        {
            ViewData["ShowWardOfficialSidebar"] = true;
            var official = await userManager.GetUserAsync(User);
            if (official is null)
            {
                throw new InvalidOperationException("The authenticated ward official account could not be found.");
            }

            if (!HasAssignment(official))
            {
                return View(model);
            }

            model.Municipality = official.AssignedMunicipality!.Trim();
            model.WardNumber = official.AssignedWardNumber;
            applications = applications.Where(application =>
                EF.Functions.Collate(application.Municipality, "NOCASE") == model.Municipality
                && application.WardNumber == model.WardNumber);
        }
        else
        {
            ViewData["ShowAdministratorSidebar"] = true;
        }

        model.Certificates = await dbContext.Certificates
            .AsNoTracking()
            .Where(certificate => applications.Any(
                application => application.Id == certificate.BirthApplicationId))
            .OrderByDescending(certificate => certificate.IssuedAtUtc)
            .Select(certificate => new CertificateListItemViewModel
            {
                Id = certificate.Id,
                CertificateNumber = certificate.CertificateNumber,
                ChildName = certificate.BirthApplication.ChildFullName,
                Municipality = certificate.BirthApplication.Municipality,
                WardNumber = certificate.BirthApplication.WardNumber,
                IssuedAtUtc = certificate.IssuedAtUtc,
                Status = certificate.Status
            })
            .ToListAsync(cancellationToken);

        model.ApprovedApplications = await applications
            .Where(application => application.Status == ApplicationStatus.Approved
                && application.Certificate == null
                && application.CertificateNumber == null)
            .OrderBy(application => application.ApprovedAtUtc)
            .Select(application => new ApprovedApplicationViewModel
            {
                Id = application.Id,
                ApplicationNumber = application.ReferenceNumber ?? "Reference pending",
                ChildName = application.ChildFullName,
                ApprovedAtUtc = application.ApprovedAtUtc,
                Municipality = application.Municipality,
                WardNumber = application.WardNumber
            })
            .ToListAsync(cancellationToken);

        return View(model);
    }

    [Authorize(Roles = RoleNames.WardOfficial + "," + RoleNames.Administrator)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(Guid id, CancellationToken cancellationToken)
    {
        var application = await GetAuthorizedApplicationAsync(id, cancellationToken);
        if (application is null)
        {
            return NotFound();
        }

        if (application.Status != ApplicationStatus.Approved)
        {
            TempData["Error"] = "A certificate can only be issued for an approved application.";
            return RedirectToAction(nameof(Manage));
        }

        if (application.Certificate is not null || application.CertificateIssuedAtUtc.HasValue)
        {
            TempData["Error"] = "A certificate has already been issued for this application.";
            return RedirectToAction(nameof(Manage));
        }

        var issuedAt = DateTime.UtcNow;
        var certificate = new Certificate
        {
            Id = Guid.NewGuid(),
            BirthApplicationId = application.Id,
            CertificateNumber = $"JSC-{issuedAt:yyyyMMdd}-{Guid.NewGuid():N}".ToUpperInvariant(),
            IssuedAtUtc = issuedAt,
            IssuedByUserId = GetUserId(),
            IssuingAuthorityDesignation = GetIssuingDesignation(application),
            Status = CertificateStatus.Valid
        };

        application.Certificate = certificate;
        application.CertificateNumber = certificate.CertificateNumber;
        application.CertificateIssuedAtUtc = issuedAt;
        application.CertificateIssuedByUserId = certificate.IssuedByUserId;
        dbContext.Certificates.Add(certificate);
        notificationService.AddCertificateIssuedNotification(application);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "The application changed during issuance. Reload the certificate queue and try again.";
            return RedirectToAction(nameof(Manage));
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Certificate issuance conflicted with an existing certificate record.");
            TempData["Error"] = "A certificate may already have been issued for this application. Refresh the queue before retrying.";
            return RedirectToAction(nameof(Manage));
        }

        TempData["Success"] = "The demonstration certificate was issued.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = RoleNames.WardOfficial + "," + RoleNames.Administrator)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(Guid id, string? reason, CancellationToken cancellationToken)
    {
        var certificate = await GetAuthorizedCertificateAsync(id, cancellationToken);
        if (certificate is null)
        {
            return NotFound();
        }

        if (certificate.Status == CertificateStatus.Revoked)
        {
            TempData["Error"] = "This certificate has already been revoked.";
            return RedirectToAction(nameof(Manage));
        }

        var trimmedReason = reason?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedReason) || trimmedReason.Length > 300)
        {
            TempData["Error"] = "A revocation reason of up to 300 characters is required.";
            return RedirectToAction(nameof(Manage));
        }

        certificate.Status = CertificateStatus.Revoked;
        certificate.RevokedAtUtc = DateTime.UtcNow;
        certificate.RevokedByUserId = GetUserId();
        certificate.RevocationReason = trimmedReason;
        notificationService.AddCertificateRevokedNotification(certificate.BirthApplication);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "This certificate was updated by another request. Reload before trying again.";
            return RedirectToAction(nameof(Manage));
        }

        TempData["Success"] = "The demonstration certificate was revoked.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = RoleNames.Citizen + "," + RoleNames.WardOfficial + "," + RoleNames.Administrator)]
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var certificate = await GetAuthorizedCertificateAsync(id, cancellationToken, asNoTracking: true);
        if (certificate is null)
        {
            return NotFound();
        }

        SetRoleArea();
        return View(certificate);
    }

    [Authorize(Roles = RoleNames.Citizen + "," + RoleNames.WardOfficial + "," + RoleNames.Administrator)]
    [HttpGet]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var certificate = await GetAuthorizedCertificateAsync(id, cancellationToken, asNoTracking: true);
        if (certificate is null)
        {
            return NotFound();
        }

        var verificationUrl = Url.Action(
            nameof(Verify),
            "Certificates",
            new { certificateNumber = certificate.CertificateNumber },
            Request.Scheme)
            ?? throw new InvalidOperationException("Could not create the certificate verification URL.");
        var pdf = documentService.GeneratePdf(certificate, verificationUrl);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "no-store";
        return File(pdf, "application/pdf", $"JanmaSewa-Certificate-{certificate.CertificateNumber}.pdf");
    }

    private async Task<BirthApplication?> GetAuthorizedApplicationAsync(Guid id, CancellationToken cancellationToken)
    {
        IQueryable<BirthApplication> query = dbContext.BirthApplications
            .Where(application => application.Id == id && application.SubmittedAtUtc != null);
        if (User.IsInRole(RoleNames.WardOfficial))
        {
            var official = await userManager.GetUserAsync(User);
            if (official is null || !HasAssignment(official))
            {
                return null;
            }

            var municipality = official.AssignedMunicipality!.Trim();
            var wardNumber = official.AssignedWardNumber!.Value;
            query = query.Where(application =>
                EF.Functions.Collate(application.Municipality, "NOCASE") == municipality
                && application.WardNumber == wardNumber);
        }

        return await query.Include(application => application.Certificate)
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<Certificate?> GetAuthorizedCertificateAsync(
        Guid id,
        CancellationToken cancellationToken,
        bool asNoTracking = false)
    {
        IQueryable<Certificate> query = dbContext.Certificates
            .Where(certificate => certificate.Id == id);
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        query = query.Include(certificate => certificate.BirthApplication)
            .Include(certificate => certificate.IssuedByUser)
            .Include(certificate => certificate.RevokedByUser);

        if (User.IsInRole(RoleNames.Citizen))
        {
            var citizenId = GetUserId();
            query = query.Where(certificate => certificate.BirthApplication.CitizenId == citizenId);
        }
        else if (User.IsInRole(RoleNames.WardOfficial))
        {
            var official = await userManager.GetUserAsync(User);
            if (official is null || !HasAssignment(official))
            {
                return null;
            }

            var municipality = official.AssignedMunicipality!.Trim();
            var wardNumber = official.AssignedWardNumber!.Value;
            query = query.Where(certificate =>
                EF.Functions.Collate(certificate.BirthApplication.Municipality, "NOCASE") == municipality
                && certificate.BirthApplication.WardNumber == wardNumber);
        }

        return await query.SingleOrDefaultAsync(cancellationToken);
    }

    private string GetIssuingDesignation(BirthApplication application)
    {
        var title = User.IsInRole(RoleNames.Administrator) ? "Administrator" : "Ward Official";
        return $"{title} - {application.Municipality}, Ward {application.WardNumber}";
    }

    private string GetUserId()
    {
        return userManager.GetUserId(User)
            ?? throw new InvalidOperationException("The authenticated account has no user identifier.");
    }

    private void SetRoleArea()
    {
        if (User.IsInRole(RoleNames.Administrator))
        {
            ViewData["ShowAdministratorSidebar"] = true;
        }
        else if (User.IsInRole(RoleNames.WardOfficial))
        {
            ViewData["ShowWardOfficialSidebar"] = true;
        }
        else
        {
            ViewData["ShowCitizenSidebar"] = true;
        }
    }

    private static bool HasAssignment(ApplicationUser official)
    {
        return !string.IsNullOrWhiteSpace(official.AssignedMunicipality)
            && official.AssignedWardNumber.HasValue;
    }

    private static string GetPublicChildName(string fullName)
    {
        return fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Not available";
    }
}
