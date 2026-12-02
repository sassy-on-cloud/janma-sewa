using System.ComponentModel.DataAnnotations;

namespace JanmaSewa.Models;

public class ApplicationStatusHistory
{
    public Guid Id { get; set; }

    public Guid BirthApplicationId { get; set; }

    public BirthApplication BirthApplication { get; set; } = null!;

    public ApplicationStatus? PreviousStatus { get; set; }

    public ApplicationStatus Status { get; set; }

    [Required]
    public string ChangedByUserId { get; set; } = string.Empty;

    public ApplicationUser ChangedByUser { get; set; } = null!;

    public DateTime ChangedAtUtc { get; set; }

    [StringLength(300)]
    public string? Note { get; set; }
}
