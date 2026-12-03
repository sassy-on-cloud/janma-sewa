using System.ComponentModel.DataAnnotations;

namespace JanmaSewa.Models;

public class BirthApplication
{
    public Guid Id { get; set; }

    [StringLength(48)]
    public string? ReferenceNumber { get; set; }

    [Required]
    public string CitizenId { get; set; } = string.Empty;

    public ApplicationUser Citizen { get; set; } = null!;

    [Required]
    [StringLength(150)]
    public string ChildFullName { get; set; } = string.Empty;

    [Required]
    public DateOnly DateOfBirth { get; set; }

    public ChildGender Gender { get; set; }

    public BirthType BirthType { get; set; }

    [Required]
    [StringLength(200)]
    public string PlaceOfBirth { get; set; } = string.Empty;

    [StringLength(200)]
    public string? HealthInstitutionName { get; set; }

    [Required]
    [StringLength(150)]
    public string FatherFullName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string FatherCitizenshipNumber { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    public string FatherPhoneNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string FatherPermanentAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string MotherFullName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string MotherCitizenshipNumber { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    public string MotherPhoneNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string MotherPermanentAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Municipality { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int WardNumber { get; set; }

    public ApplicantRelationship ApplicantRelationship { get; set; }

    [Required]
    [Phone]
    [StringLength(30)]
    public string ApplicantPhoneNumber { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string ApplicantEmail { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string CurrentAddress { get; set; } = string.Empty;

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? SubmittedAtUtc { get; set; }

    [StringLength(48)]
    public string? CertificateNumber { get; set; }

    public DateTime? ApprovedAtUtc { get; set; }

    public string? ApprovedByUserId { get; set; }

    public ApplicationUser? ApprovedByUser { get; set; }

    public DateTime? CertificateIssuedAtUtc { get; set; }

    public string? CertificateIssuedByUserId { get; set; }

    public ApplicationUser? CertificateIssuedByUser { get; set; }

    public ICollection<UploadedDocument> UploadedDocuments { get; set; } = new List<UploadedDocument>();

    public ICollection<ApplicationStatusHistory> StatusHistory { get; set; } = new List<ApplicationStatusHistory>();

    public ICollection<ApplicationReviewNote> ReviewNotes { get; set; } = new List<ApplicationReviewNote>();

    public Certificate? Certificate { get; set; }
}
