using JanmaSewa.Data;
using JanmaSewa.Models;

namespace JanmaSewa.Services;

public class CitizenNotificationService(ApplicationDbContext dbContext)
{
    public void AddStatusNotification(BirthApplication application, ApplicationStatus status)
    {
        var (type, title, message) = status switch
        {
            ApplicationStatus.Submitted => (
                CitizenNotificationType.ApplicationSubmitted,
                "Application submitted",
                "Your application has been submitted for processing."),
            ApplicationStatus.UnderReview => (
                CitizenNotificationType.ApplicationUnderReview,
                "Application under review",
                "A ward official has started reviewing your application."),
            ApplicationStatus.CorrectionRequired => (
                CitizenNotificationType.CorrectionRequested,
                "Correction requested",
                "A ward official has requested changes to your application."),
            ApplicationStatus.Approved => (
                CitizenNotificationType.ApplicationApproved,
                "Application approved",
                "Your application has been approved."),
            ApplicationStatus.Rejected => (
                CitizenNotificationType.ApplicationRejected,
                "Application rejected",
                "A ward official has updated your application decision. Check the application details for remarks."),
            _ => ((CitizenNotificationType Type, string Title, string Message)?)null
        } ?? throw new ArgumentOutOfRangeException(nameof(status), status, "Draft applications do not generate notifications.");

        Add(application, type, title, message);
    }

    public void AddCertificateIssuedNotification(BirthApplication application)
    {
        Add(
            application,
            CitizenNotificationType.CertificateIssued,
            "Certificate issued",
            "A certificate has been issued for your application.");
    }

    public void AddCertificateRevokedNotification(BirthApplication application)
    {
        Add(
            application,
            CitizenNotificationType.CertificateRevoked,
            "Certificate revoked",
            "The demonstration certificate for your application has been revoked. Check the certificate details for the reason.");
    }

    private void Add(
        BirthApplication application,
        CitizenNotificationType type,
        string title,
        string message)
    {
        dbContext.CitizenNotifications.Add(new CitizenNotification
        {
            Id = Guid.NewGuid(),
            CitizenId = application.CitizenId,
            BirthApplicationId = application.Id,
            Type = type,
            Title = title,
            Message = message,
            CreatedAtUtc = DateTime.UtcNow
        });
    }
}
