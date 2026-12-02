namespace JanmaSewa.Models;

public enum ApplicationStatus
{
    Draft,
    Submitted,
    UnderReview,
    CorrectionRequired,
    Approved,
    Rejected
}

public static class ApplicationStatusExtensions
{
    public static string ToDisplayName(this ApplicationStatus status)
    {
        return status switch
        {
            ApplicationStatus.UnderReview => "Under review",
            ApplicationStatus.CorrectionRequired => "Correction required",
            _ => status.ToString()
        };
    }
}
