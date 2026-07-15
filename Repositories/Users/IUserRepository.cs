using Microsoft.AspNetCore.Identity;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Users;

public interface IUserRepository
{
    Task<IUserRepositoryTransaction> BeginTransactionAsync(
        string lockResource,
        CancellationToken cancellationToken = default);

    Task<PagedResult<UserListRecord>> GetPagedAsync(
        UserQuery query,
        CancellationToken cancellationToken = default);

    Task<ApplicationUser?> FindByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<ApplicationUser?> FindByUserNameAsync(
        string userName,
        CancellationToken cancellationToken = default);

    Task<ApplicationUser?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IdentityRole>> GetRolesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetCurrentRolesAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default);

    Task<int> CountActiveUsersInRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> CreateAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> CreateWithRoleAsync(
        ApplicationUser user,
        string password,
        string roleName,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> UpdateAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> UpdateProfileAsync(
        ApplicationUser user,
        string userName,
        string email,
        string? phoneNumber,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> UpdateAccountAsync(
        ApplicationUser user,
        string userName,
        string email,
        string? phoneNumber,
        IReadOnlyCollection<string> currentRoles,
        string roleName,
        bool updateSecurityStamp,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> SetUserNameAsync(
        ApplicationUser user,
        string userName,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> SetEmailAsync(
        ApplicationUser user,
        string email,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> SetPhoneNumberAsync(
        ApplicationUser user,
        string? phoneNumber,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> AddRoleAsync(
        ApplicationUser user,
        string roleName,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> RemoveRolesAsync(
        ApplicationUser user,
        IEnumerable<string> roleNames,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> UpdateSecurityStampAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default);

    Task<IdentityResult> ChangePasswordAsync(
        ApplicationUser user,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<SignInResult> PasswordSignInAsync(
        ApplicationUser user,
        string password,
        bool isPersistent,
        bool lockoutOnFailure,
        CancellationToken cancellationToken = default);

    Task RefreshSignInAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default);

    Task SignOutAsync(CancellationToken cancellationToken = default);
}

public interface IUserRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class UserQuery
{
    public string? SearchTerm { get; init; }
    public string? RoleName { get; init; }
    public bool? IsActive { get; init; }
    public string SortBy { get; init; } = "fullName";
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record UserListRecord
{
    public required string Id { get; init; }
    public string? UserName { get; init; }
    public required string FullName { get; init; }
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public bool IsActive { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public string? RoleName { get; init; }
}
