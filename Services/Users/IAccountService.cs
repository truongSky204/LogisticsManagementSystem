using TransportLogisticsManagement.ViewModels.Users;

namespace TransportLogisticsManagement.Services.Users;

public interface IAccountService
{
    Task<UserOperationResult> LoginAsync(
        LoginViewModel viewModel,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<UserOperationResult> ChangePasswordAsync(
        string userId,
        ChangePasswordViewModel viewModel,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
