using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class CertificateVerificationViewModel
{
    public string? CertificateNumber { get; set; }

    public CertificateVerificationResult Result { get; set; } = CertificateVerificationResult.NotSearched;

    public string? ChildName { get; set; }

    public DateTime? RegistrationDateUtc { get; set; }

    public string? Municipality { get; set; }

    public int? WardNumber { get; set; }

    public DateTime? IssuedAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
}

public enum CertificateVerificationResult
{
    NotSearched,
    Valid,
    NotFound,
    Revoked
}
