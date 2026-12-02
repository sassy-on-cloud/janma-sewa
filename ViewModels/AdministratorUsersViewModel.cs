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
}
