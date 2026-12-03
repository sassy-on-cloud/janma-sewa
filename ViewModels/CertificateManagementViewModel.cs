using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class CertificateManagementViewModel
{
    public string Municipality { get; set; } = string.Empty;

    public int? WardNumber { get; set; }

    public bool IsAdministrator { get; set; }

    public List<CertificateListItemViewModel> Certificates { get; set; } = [];

    public List<ApprovedApplicationViewModel> ApprovedApplications { get; set; } = [];
}

public class CertificateListItemViewModel
{
    public Guid Id { get; set; }

    public string CertificateNumber { get; set; } = string.Empty;

    public string ChildName { get; set; } = string.Empty;

    public string Municipality { get; set; } = string.Empty;

    public int WardNumber { get; set; }

    public DateTime IssuedAtUtc { get; set; }

    public CertificateStatus Status { get; set; }
}

public class ApprovedApplicationViewModel
{
    public Guid Id { get; set; }

    public string ApplicationNumber { get; set; } = string.Empty;

    public string ChildName { get; set; } = string.Empty;

    public DateTime? ApprovedAtUtc { get; set; }

    public string Municipality { get; set; } = string.Empty;

    public int WardNumber { get; set; }
}
