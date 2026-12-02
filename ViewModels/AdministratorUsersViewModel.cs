namespace JanmaSewa.ViewModels;

public class AdministratorUsersViewModel
{
    public IReadOnlyList<AdministratorUserRowViewModel> Users { get; init; } =
        Array.Empty<AdministratorUserRowViewModel>();
}

public class AdministratorUserRowViewModel
{
    public string UserId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string? AssignedMunicipality { get; init; }
    public int? AssignedWardNumber { get; init; }
    public bool IsCurrentUser { get; init; }
}

public class AdministratorChangeRoleViewModel
{
    [System.ComponentModel.DataAnnotations.Required]
    public string UserId { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public string Role { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(150)]
    public string? AssignedMunicipality { get; set; }

    [System.ComponentModel.DataAnnotations.Range(1, 99)]
    public int? AssignedWardNumber { get; set; }
}
