namespace TransportLogisticsManagement.ViewModels.Users;

public sealed class UserDetailsViewModel
{
    public required string Id { get; init; }
    public required string UserName { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public string? PhoneNumber { get; init; }
    public required string RoleName { get; init; }
    public required string RoleDisplayName { get; init; }
    public bool IsActive { get; init; }
    public bool IsCurrentUser { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public required string CreatedBy { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? UpdatedBy { get; init; }

    public string StatusDisplayName => IsActive ? "Hoạt động" : "Ngừng hoạt động";
    public string StatusCssClass => IsActive ? "user-status-active" : "user-status-inactive";
}
