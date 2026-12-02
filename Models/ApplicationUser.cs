using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace JanmaSewa.Models;

public class ApplicationUser : IdentityUser
{
    [PersonalData]
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(150)]
    public string? AssignedMunicipality { get; set; }

    [Range(1, 99)]
    public int? AssignedWardNumber { get; set; }

    public ICollection<BirthApplication> BirthApplications { get; set; } = new List<BirthApplication>();

    public ICollection<CitizenNotification> Notifications { get; set; } = new List<CitizenNotification>();
}
