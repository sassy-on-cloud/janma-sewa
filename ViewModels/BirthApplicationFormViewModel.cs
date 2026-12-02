using System.ComponentModel.DataAnnotations;
using JanmaSewa.Models;
using Microsoft.AspNetCore.Http;

namespace JanmaSewa.ViewModels;

public class BirthApplicationFormViewModel : IValidatableObject
{
    [Required]
    [StringLength(150)]
    [Display(Name = "Child's full name")]
    public string ChildFullName { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required]
    [EnumDataType(typeof(ChildGender))]
    public ChildGender? Gender { get; set; }

    [Required]
    [EnumDataType(typeof(BirthType))]
    [Display(Name = "Birth type")]
    public BirthType? BirthType { get; set; }

    [Required]
    [StringLength(200)]
    [Display(Name = "Place of birth")]
    public string PlaceOfBirth { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Hospital or health institution name (optional)")]
    public string? HealthInstitutionName { get; set; }

    [Required]
    [StringLength(150)]
    [Display(Name = "Father's full name")]
    public string FatherFullName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Father's citizenship number (demo field)")]
    public string FatherCitizenshipNumber { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    [Display(Name = "Father's phone number")]
    public string FatherPhoneNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    [Display(Name = "Father's permanent address")]
    public string FatherPermanentAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Mother's full name")]
    public string MotherFullName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Mother's citizenship number (demo field)")]
    public string MotherCitizenshipNumber { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    [Display(Name = "Mother's phone number")]
    public string MotherPhoneNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    [Display(Name = "Mother's permanent address")]
    public string MotherPermanentAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Municipality { get; set; } = string.Empty;

    [Required]
    [Range(1, 99)]
    [Display(Name = "Ward number")]
    public int? WardNumber { get; set; }

    [Required]
    [EnumDataType(typeof(ApplicantRelationship))]
    [Display(Name = "Applicant's relationship to the child")]
    public ApplicantRelationship? ApplicantRelationship { get; set; }

    [Required]
    [Phone]
    [StringLength(30)]
    [Display(Name = "Applicant's contact phone")]
    public string ApplicantPhoneNumber { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Applicant's contact email")]
    public string ApplicantEmail { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    [Display(Name = "Current address")]
    public string CurrentAddress { get; set; } = string.Empty;

    [Display(Name = "Hospital birth report")]
    public IFormFile? HospitalBirthReport { get; set; }

    [Display(Name = "Father's citizenship document")]
    public IFormFile? FatherCitizenshipDocument { get; set; }

    [Display(Name = "Mother's citizenship document")]
    public IFormFile? MotherCitizenshipDocument { get; set; }

    [Display(Name = "Other supporting documents")]
    public List<IFormFile> OtherDocuments { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfBirth.HasValue && DateOfBirth.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Date of birth cannot be in the future.",
                [nameof(DateOfBirth)]);
        }
    }
}

public static class DocumentUploadRules
{
    public const long MaximumFileSizeBytes = 5 * 1024 * 1024;
    public const long MaximumTotalSizeBytes = 20 * 1024 * 1024;
    public const int MaximumOtherDocuments = 5;
}
