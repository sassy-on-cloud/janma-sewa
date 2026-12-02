using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class WardApplicationReviewViewModel
{
    public BirthApplication Application { get; init; } = null!;

    public IReadOnlyList<ApplicationReviewNote> ReviewNotes { get; init; } =
        Array.Empty<ApplicationReviewNote>();

    public string Municipality { get; init; } = string.Empty;
    public int WardNumber { get; init; }
}
