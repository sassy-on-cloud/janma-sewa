using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class MyApplicationsViewModel
{
    public IReadOnlyList<ApplicationListItemViewModel> Applications { get; init; } = [];

    public string? Search { get; init; }

    public ApplicationStatus? Status { get; init; }

    public int Page { get; init; } = 1;

    public int TotalPages { get; init; } = 1;

    public int TotalApplications { get; init; }
}

public class ApplicationListItemViewModel
{
    public Guid Id { get; init; }

    public string? ReferenceNumber { get; init; }

    public string ChildFullName { get; init; } = string.Empty;

    public DateTime? SubmittedAtUtc { get; init; }

    public ApplicationStatus Status { get; init; }

    public DateTime LastUpdatedAtUtc { get; init; }
}
