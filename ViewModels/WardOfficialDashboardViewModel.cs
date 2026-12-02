using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class WardOfficialDashboardViewModel
{
    public string? Municipality { get; init; }
    public int? WardNumber { get; init; }
    public int TotalApplications { get; init; }
    public int NewSubmissions { get; init; }
    public int UnderReview { get; init; }
    public int CorrectionRequired { get; init; }
    public int Approved { get; init; }
    public int Rejected { get; init; }
    public IReadOnlyList<WardApplicationRowViewModel> RecentApplications { get; init; } =
        Array.Empty<WardApplicationRowViewModel>();

    public bool HasAssignment => !string.IsNullOrWhiteSpace(Municipality) && WardNumber.HasValue;
}
