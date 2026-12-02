using System.ComponentModel.DataAnnotations;

namespace JanmaSewa.Models;

public class CitizenNotification
{
    public Guid Id { get; set; }

    [Required]
    public string CitizenId { get; set; } = string.Empty;

    public ApplicationUser Citizen { get; set; } = null!;

    public Guid BirthApplicationId { get; set; }

    public BirthApplication BirthApplication { get; set; } = null!;

    public CitizenNotificationType Type { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? ReadAtUtc { get; set; }
}
