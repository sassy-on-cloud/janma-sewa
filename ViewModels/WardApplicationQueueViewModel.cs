using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class WardApplicationQueueViewModel
{
    public string Municipality { get; init; } = string.Empty;
    public int WardNumber { get; init; }
    public string? Search { get; init; }
    public ApplicationStatus? Status { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public string Sort { get; init; } = "submitted";
    public bool Descending { get; init; } = true;
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalApplications { get; init; }
    public string? FilterError { get; init; }
    public IReadOnlyList<WardApplicationRowViewModel> Applications { get; init; } =
        Array.Empty<WardApplicationRowViewModel>();
}

public class WardApplicationRowViewModel
{
    public Guid Id { get; init; }
    public string ApplicationNumber { get; init; } = string.Empty;
    public string ChildName { get; init; } = string.Empty;
    public string ApplicantName { get; init; } = string.Empty;
    public DateTime SubmittedAtUtc { get; init; }
    public string Municipality { get; init; } = string.Empty;
    public int WardNumber { get; init; }
    public ApplicationStatus Status { get; init; }
}
