using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class AdministratorDashboardViewModel
{
    public int TotalApplications { get; init; }
    public int NewSubmissions { get; init; }
    public int PendingReviews { get; init; }
    public int UnderReview { get; init; }
    public int CorrectionRequired { get; init; }
    public int Approved { get; init; }
    public int Rejected { get; init; }
    public int CertificatesIssued { get; init; }

    public IReadOnlyList<ApplicationStatusSummaryViewModel> ApplicationsByStatus { get; init; } =
        Array.Empty<ApplicationStatusSummaryViewModel>();

    public IReadOnlyList<ApplicationMonthSummaryViewModel> ApplicationsByMonth { get; init; } =
        Array.Empty<ApplicationMonthSummaryViewModel>();
}

public class ApplicationStatusSummaryViewModel
{
    public ApplicationStatus Status { get; init; }
    public int Count { get; init; }
    public int Percentage { get; init; }
}

public class ApplicationMonthSummaryViewModel
{
    public string Label { get; init; } = string.Empty;
    public int Count { get; init; }
}
