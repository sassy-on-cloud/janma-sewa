using System.ComponentModel.DataAnnotations;

namespace JanmaSewa.Models;

public class UploadedDocument
{
    public Guid Id { get; set; }

    public Guid BirthApplicationId { get; set; }

    public BirthApplication BirthApplication { get; set; } = null!;

    public SupportingDocumentType DocumentType { get; set; }

    [Required]
    [StringLength(80)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public DateTime UploadedAtUtc { get; set; }
}
