using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class CitizenDashboardViewModel
{
    public string CitizenName { get; init; } = string.Empty;

    public int TotalApplications { get; init; }

    public int SubmittedApplications { get; init; }

    public int ApplicationsUnderReview { get; init; }

    public int ApprovedApplications { get; init; }

    public int ApplicationsRequiringCorrections { get; init; }

    public int UnreadNotifications { get; init; }

    public IReadOnlyList<BirthApplication> RecentApplications { get; init; } = [];
}
