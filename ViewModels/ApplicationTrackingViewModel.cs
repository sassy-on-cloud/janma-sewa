using JanmaSewa.Models;

namespace JanmaSewa.ViewModels;

public class ApplicationTrackingViewModel
{
    public string ReferenceNumber { get; set; } = string.Empty;

    public bool SearchPerformed { get; set; }

    public BirthApplication? Application { get; set; }
}
