using Microsoft.AspNetCore.Identity;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Users;
using TransportLogisticsManagement.ViewModels.Users;

namespace TransportLogisticsManagement.Services.Users;

public sealed class AccountService(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    ILogger<AccountService> logger) : IAccountService
{
    public async Task<UserOperationResult> LoginAsync(
        LoginViewModel viewModel,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var login = viewModel.UserName.Trim();
        await using var transaction = await userRepository
            .BeginTransactionAsync(IdentityLockResources.Users, cancellationToken);

        var user = await userRepository.FindByUserNameAsync(login, cancellationToken)
            ?? await userRepository.FindByEmailAsync(login, cancellationToken);

        if (user is null || !user.IsActive || user.IsDeleted)
        {
            await WriteAuditAsync(
                user?.Id,
                "LoginFailed",
                user?.Id,
                "Đăng nhập thất bại.",
                ipAddress,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return UserOperationResult.Failure(
                string.Empty,
                "Tên đăng nhập hoặc mật khẩu không đúng.");
        }

        try
        {
            var signInResult = await userRepository.PasswordSignInAsync(
                user,
                viewModel.Password,
                viewModel.RememberMe,
                lockoutOnFailure: true,
                cancellationToken);

            if (!signInResult.Succeeded)
            {
                await WriteAuditAsync(
                    user.Id,
                    "LoginFailed",
                    user.Id,
                    signInResult.IsLockedOut
                        ? "Đăng nhập thất bại do tài khoản tạm thời bị khóa."
                        : "Đăng nhập thất bại.",
                    ipAddress,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return UserOperationResult.Failure(
                    string.Empty,
                    "Tên đăng nhập hoặc mật khẩu không đúng.");
            }

            user.LastLoginAt = DateTimeOffset.UtcNow;
            var updateResult = await userRepository.UpdateAsync(user, cancellationToken);
            if (!updateResult.Succeeded)
            {
                logger.LogWarning(
                    "Unable to update LastLoginAt for user {UserId}: {Errors}",
                    user.Id,
                    string.Join("; ", updateResult.Errors.Select(error => error.Description)));

                await userRepository.SignOutAsync(CancellationToken.None);
                return UserOperationResult.Failure(
                    string.Empty,
                    "Không thể đăng nhập vào lúc này. Vui lòng thử lại.");
            }

            await WriteAuditAsync(
                user.Id,
                "Login",
                user.Id,
                "Đăng nhập thành công.",
                ipAddress,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return UserOperationResult.Success();
        }
        catch
        {
            await userRepository.SignOutAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task LogoutAsync(
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await userRepository
            .BeginTransactionAsync(IdentityLockResources.Users, cancellationToken);

        await WriteAuditAsync(
            userId,
            "Logout",
            userId,
            "Đăng xuất khỏi hệ thống.",
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        await userRepository.SignOutAsync(cancellationToken);
    }

    public async Task<UserOperationResult> ChangePasswordAsync(
        string userId,
        ChangePasswordViewModel viewModel,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await userRepository
            .BeginTransactionAsync(IdentityLockResources.Users, cancellationToken);

        var user = await userRepository.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserOperationResult.NotFound();
        }

        if (!user.IsActive || user.IsDeleted)
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Tài khoản không còn được phép hoạt động.");
        }

        if (string.Equals(
                viewModel.CurrentPassword,
                viewModel.NewPassword,
                StringComparison.Ordinal))
        {
            return UserOperationResult.Failure(
                nameof(viewModel.NewPassword),
                "Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        var result = await userRepository.ChangePasswordAsync(
            user,
            viewModel.CurrentPassword,
            viewModel.NewPassword,
            cancellationToken);

        if (!result.Succeeded)
        {
            return MapPasswordErrors(result);
        }

        user.UpdatedAt = DateTimeOffset.UtcNow;
        user.UpdatedBy = user.Id;
        var updateResult = await userRepository.UpdateAsync(user, cancellationToken);
        if (!updateResult.Succeeded)
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Không thể cập nhật mật khẩu vào lúc này. Vui lòng thử lại.");
        }

        await WriteAuditAsync(
            user.Id,
            "ChangePassword",
            user.Id,
            "Đổi mật khẩu thành công.",
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        await userRepository.RefreshSignInAsync(user, cancellationToken);

        return UserOperationResult.Success();
    }

    private async Task WriteAuditAsync(
        string? userId,
        string action,
        string? entityId,
        string details,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        await auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = userId,
                Action = action,
                EntityType = nameof(ApplicationUser),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

        await auditLogRepository.SaveChangesAsync(cancellationToken);
    }

    private static UserOperationResult MapPasswordErrors(IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(error => error.Code == "PasswordMismatch"
                ? nameof(ChangePasswordViewModel.CurrentPassword)
                : error.Code.StartsWith("Password", StringComparison.Ordinal)
                    ? nameof(ChangePasswordViewModel.NewPassword)
                    : string.Empty)
            .ToDictionary(
                group => group.Key,
                group => string.Join(" ", group.Select(error => error.Description)));

        return UserOperationResult.Failure(errors);
    }

    private static string? NormalizeIpAddress(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return null;
        }

        var normalized = ipAddress.Trim();
        return normalized.Length <= 45 ? normalized : normalized[..45];
    }
}
