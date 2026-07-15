using TransportLogisticsManagement.ViewModels.Users;

namespace TransportLogisticsManagement.Services.Users;

public interface IUserService
{
    Task<UserIndexViewModel> GetIndexAsync(
        UserIndexQueryViewModel query,
        string currentUserId,
        CancellationToken cancellationToken = default);

    Task<UserDetailsViewModel?> GetDetailsAsync(
        string id,
        string currentUserId,
        CancellationToken cancellationToken = default);

    Task<CreateUserViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<EditUserViewModel?> GetEditViewModelAsync(
        string id,
        string currentUserId,
        CancellationToken cancellationToken = default);

    Task<AssignRoleViewModel?> GetAssignRoleViewModelAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task PopulateRoleOptionsAsync(
        UserFormViewModel viewModel,
        CancellationToken cancellationToken = default);

    Task PopulateRoleOptionsAsync(
        AssignRoleViewModel viewModel,
        CancellationToken cancellationToken = default);

    Task<UserOperationResult> CreateAsync(
        CreateUserViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<UserOperationResult> UpdateAsync(
        EditUserViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<UserOperationResult> AssignRoleAsync(
        AssignRoleViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<UserOperationResult> SetStatusAsync(
        string id,
        bool isActive,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class UserOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static UserOperationResult Success() => new() { Succeeded = true };

    public static UserOperationResult NotFound() => new() { IsNotFound = true };

    public static UserOperationResult Failure(string key, string message) =>
        new()
        {
            Errors = new Dictionary<string, string> { [key] = message }
        };

    public static UserOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };
}
