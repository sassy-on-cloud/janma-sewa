using System.ComponentModel.DataAnnotations;

namespace JanmaSewa.Models;

public class ApplicationReviewNote
{
    public Guid Id { get; set; }

    public Guid BirthApplicationId { get; set; }

    public BirthApplication BirthApplication { get; set; } = null!;

    [Required]
    public string OfficialUserId { get; set; } = string.Empty;

    public ApplicationUser OfficialUser { get; set; } = null!;

    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Note { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}
