using System.ComponentModel.DataAnnotations;

namespace JanmaSewa.Models;

public class Certificate
{
    public Guid Id { get; set; }

    public Guid BirthApplicationId { get; set; }

    public BirthApplication BirthApplication { get; set; } = null!;

    [Required]
    [StringLength(48)]
    public string CertificateNumber { get; set; } = string.Empty;

    public DateTime IssuedAtUtc { get; set; }

    [Required]
    public string IssuedByUserId { get; set; } = string.Empty;

    public ApplicationUser IssuedByUser { get; set; } = null!;

    [Required]
    [StringLength(150)]
    public string IssuingAuthorityDesignation { get; set; } = string.Empty;

    public CertificateStatus Status { get; set; } = CertificateStatus.Valid;

    public DateTime? RevokedAtUtc { get; set; }

    public string? RevokedByUserId { get; set; }

    public ApplicationUser? RevokedByUser { get; set; }

    [StringLength(300)]
    public string? RevocationReason { get; set; }
}
