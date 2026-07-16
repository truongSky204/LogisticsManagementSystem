using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Users;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Users;

namespace TransportLogisticsManagement.Services.Users;

public sealed partial class UserService(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : IUserService
{
    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    private static readonly string[] AllowedSortColumns =
    [
        "fullName",
        "userName",
        "email",
        "role",
        "isActive",
        "createdAt"
    ];

    public async Task<UserIndexViewModel> GetIndexAsync(
        UserIndexQueryViewModel query,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = string.IsNullOrWhiteSpace(query.SearchTerm)
            ? null
            : query.SearchTerm.Trim();
        var roleName = NormalizeRoleName(query.RoleName);
        var pageSize = AllowedPageSizes.Contains(query.PageSize) ? query.PageSize : 10;
        var sortBy = AllowedSortColumns.FirstOrDefault(column =>
                string.Equals(column, query.SortBy, StringComparison.OrdinalIgnoreCase))
            ?? "fullName";
        var sortDirection = string.Equals(
            query.SortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase)
            ? "desc"
            : "asc";

        var result = await userRepository.GetPagedAsync(
            new UserQuery
            {
                SearchTerm = searchTerm,
                RoleName = roleName,
                IsActive = query.IsActive,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);

        return new UserIndexViewModel
        {
            Items = result.Items
                .Select(user => MapListItem(user, currentUserId))
                .ToList(),
            Roles = await BuildRoleOptionsAsync(cancellationToken),
            SearchTerm = searchTerm,
            RoleName = roleName,
            IsActive = query.IsActive,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalItems = result.TotalItems,
            TotalPages = result.TotalPages
        };
    }

    public async Task<UserDetailsViewModel?> GetDetailsAsync(
        string id,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.FindByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roles = await userRepository.GetCurrentRolesAsync(user, cancellationToken);
        var roleName = roles.FirstOrDefault() ?? string.Empty;
        var actors = await auditActorService.ResolveAsync(
            user.CreatedBy,
            user.UpdatedBy,
            cancellationToken);

        return new UserDetailsViewModel
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            RoleName = roleName,
            RoleDisplayName = GetRoleDisplayName(roleName),
            IsActive = user.IsActive,
            IsCurrentUser = user.Id == currentUserId,
            CreatedAt = user.CreatedAt,
            CreatedBy = actors.CreatedBy,
            UpdatedAt = user.UpdatedAt,
            UpdatedBy = actors.UpdatedBy
        };
    }

    public async Task<CreateUserViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        return new CreateUserViewModel
        {
            IsActive = true,
            RoleOptions = await BuildRoleOptionsAsync(cancellationToken)
        };
    }

    public async Task<EditUserViewModel?> GetEditViewModelAsync(
        string id,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.FindByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roles = await userRepository.GetCurrentRolesAsync(user, cancellationToken);

        return new EditUserViewModel
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            RoleName = roles.FirstOrDefault() ?? string.Empty,
            IsActive = user.IsActive,
            IsCurrentUser = user.Id == currentUserId,
            RoleOptions = await BuildRoleOptionsAsync(cancellationToken)
        };
    }

    public async Task<AssignRoleViewModel?> GetAssignRoleViewModelAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.FindByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roles = await userRepository.GetCurrentRolesAsync(user, cancellationToken);
        var roleName = roles.FirstOrDefault() ?? string.Empty;

        return new AssignRoleViewModel
        {
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = user.FullName,
            CurrentRoleDisplayName = GetRoleDisplayName(roleName),
            RoleName = roleName,
            RoleOptions = await BuildRoleOptionsAsync(cancellationToken)
        };
    }

    public async Task PopulateRoleOptionsAsync(
        UserFormViewModel viewModel,
        CancellationToken cancellationToken = default)
    {
        viewModel.RoleOptions = await BuildRoleOptionsAsync(cancellationToken);
    }

    public async Task PopulateRoleOptionsAsync(
        AssignRoleViewModel viewModel,
        CancellationToken cancellationToken = default)
    {
        viewModel.RoleOptions = await BuildRoleOptionsAsync(cancellationToken);
    }

    public async Task<UserOperationResult> CreateAsync(
        CreateUserViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateFormAsync(viewModel, null, cancellationToken);

        if (string.IsNullOrWhiteSpace(viewModel.Password))
        {
            errors[nameof(viewModel.Password)] = "Vui lòng nhập mật khẩu ban đầu.";
        }
        else if (viewModel.Password.Length is < 8 or > 100)
        {
            errors[nameof(viewModel.Password)] = "Mật khẩu phải có từ 8 đến 100 ký tự.";
        }

        if (!string.Equals(
                viewModel.Password,
                viewModel.ConfirmPassword,
                StringComparison.Ordinal))
        {
            errors[nameof(viewModel.ConfirmPassword)] = "Mật khẩu xác nhận không khớp.";
        }

        if (errors.Count > 0)
        {
            return UserOperationResult.Failure(errors);
        }

        await using var transaction = await userRepository
            .BeginTransactionAsync(IdentityLockResources.Users, cancellationToken);

        var roleName = NormalizeRoleName(viewModel.RoleName)!;
        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            UserName = viewModel.UserName.Trim(),
            Email = viewModel.Email.Trim(),
            EmailConfirmed = true,
            PhoneNumber = NormalizeOptional(viewModel.PhoneNumber),
            FullName = viewModel.FullName.Trim(),
            IsActive = viewModel.IsActive,
            LockoutEnabled = true,
            LockoutEnd = viewModel.IsActive ? null : DateTimeOffset.MaxValue,
            CreatedAt = now,
            CreatedBy = actorUserId
        };

        var result = await userRepository.CreateWithRoleAsync(
            user,
            viewModel.Password,
            roleName,
            cancellationToken);

        if (!result.Succeeded)
        {
            return MapIdentityErrors(result, includePasswordField: true);
        }

        await WriteAuditAsync(
            actorUserId,
            "CreateUser",
            user.Id,
            $"Tạo tài khoản '{user.UserName}' với vai trò '{roleName}'.",
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return UserOperationResult.Success();
    }

    public async Task<UserOperationResult> UpdateAsync(
        EditUserViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await userRepository
            .BeginTransactionAsync(IdentityLockResources.Users, cancellationToken);

        var user = await userRepository.FindByIdAsync(viewModel.Id, cancellationToken);
        if (user is null)
        {
            return UserOperationResult.NotFound();
        }

        var errors = await ValidateFormAsync(viewModel, user.Id, cancellationToken);
        if (errors.Count > 0)
        {
            return UserOperationResult.Failure(errors);
        }

        var currentRoles = await userRepository.GetCurrentRolesAsync(user, cancellationToken);
        var currentRole = currentRoles.FirstOrDefault() ?? string.Empty;
        var newRole = NormalizeRoleName(viewModel.RoleName)!;
        var roleChanged = !string.Equals(
            currentRole,
            newRole,
            StringComparison.OrdinalIgnoreCase);
        var statusChanged = user.IsActive != viewModel.IsActive;
        var identityChanged =
            !string.Equals(user.UserName, viewModel.UserName.Trim(), StringComparison.Ordinal) ||
            !string.Equals(user.Email, viewModel.Email.Trim(), StringComparison.OrdinalIgnoreCase);

        var guardResult = await ValidateProtectedAdminChangeAsync(
            user,
            currentRoles,
            newRole,
            viewModel.IsActive,
            actorUserId,
            cancellationToken);

        if (!guardResult.Succeeded)
        {
            return guardResult;
        }

        user.FullName = viewModel.FullName.Trim();
        user.IsActive = viewModel.IsActive;
        if (statusChanged)
        {
            user.LockoutEnd = viewModel.IsActive ? null : DateTimeOffset.MaxValue;
        }

        user.UpdatedAt = DateTimeOffset.UtcNow;
        user.UpdatedBy = actorUserId;

        var updateResult = await userRepository.UpdateAccountAsync(
            user,
            viewModel.UserName.Trim(),
            viewModel.Email.Trim(),
            NormalizeOptional(viewModel.PhoneNumber),
            currentRoles,
            newRole,
            updateSecurityStamp: roleChanged || statusChanged || identityChanged,
            cancellationToken);

        if (!updateResult.Succeeded)
        {
            return MapIdentityErrors(updateResult, includePasswordField: false);
        }

        await WriteAuditAsync(
            actorUserId,
            "UpdateUser",
            user.Id,
            $"Cập nhật tài khoản '{user.UserName}', vai trò '{newRole}', trạng thái '{GetStatusDisplayName(user.IsActive)}'.",
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        if (user.Id == actorUserId)
        {
            await userRepository.RefreshSignInAsync(user, cancellationToken);
        }

        return UserOperationResult.Success();
    }

    public async Task<UserOperationResult> AssignRoleAsync(
        AssignRoleViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await userRepository
            .BeginTransactionAsync(IdentityLockResources.Users, cancellationToken);

        var user = await userRepository.FindByIdAsync(viewModel.UserId, cancellationToken);
        if (user is null)
        {
            return UserOperationResult.NotFound();
        }

        var newRole = NormalizeRoleName(viewModel.RoleName);
        if (newRole is null || !await RoleExistsAsync(newRole, cancellationToken))
        {
            return UserOperationResult.Failure(
                nameof(viewModel.RoleName),
                "Vai trò đã chọn không hợp lệ.");
        }

        var currentRoles = await userRepository.GetCurrentRolesAsync(user, cancellationToken);
        var currentRole = currentRoles.FirstOrDefault() ?? string.Empty;

        var guardResult = await ValidateProtectedAdminChangeAsync(
            user,
            currentRoles,
            newRole,
            user.IsActive,
            actorUserId,
            cancellationToken);

        if (!guardResult.Succeeded)
        {
            return guardResult;
        }

        if (string.Equals(currentRole, newRole, StringComparison.OrdinalIgnoreCase) &&
            currentRoles.Count == 1)
        {
            return UserOperationResult.Success();
        }

        user.UpdatedAt = DateTimeOffset.UtcNow;
        user.UpdatedBy = actorUserId;

        var result = await userRepository.UpdateAccountAsync(
            user,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            currentRoles,
            newRole,
            updateSecurityStamp: true,
            cancellationToken);

        if (!result.Succeeded)
        {
            return MapIdentityErrors(result, includePasswordField: false);
        }

        await WriteAuditAsync(
            actorUserId,
            "AssignRole",
            user.Id,
            $"Đổi vai trò tài khoản '{user.UserName}' từ '{GetRoleDisplayName(currentRole)}' sang '{newRole}'.",
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return UserOperationResult.Success();
    }

    public async Task<UserOperationResult> SetStatusAsync(
        string id,
        bool isActive,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await userRepository
            .BeginTransactionAsync(IdentityLockResources.Users, cancellationToken);

        var user = await userRepository.FindByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return UserOperationResult.NotFound();
        }

        if (user.Id == actorUserId)
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Bạn không thể tự thay đổi trạng thái tài khoản của chính mình.");
        }

        var currentRoles = await userRepository.GetCurrentRolesAsync(user, cancellationToken);
        var currentRole = currentRoles.FirstOrDefault() ?? string.Empty;
        var newStatus = isActive;

        if (user.IsActive == newStatus)
        {
            return UserOperationResult.Success();
        }

        if (!newStatus &&
            currentRoles.Contains(ApplicationRoles.Admin, StringComparer.OrdinalIgnoreCase) &&
            await userRepository.CountActiveUsersInRoleAsync(
                ApplicationRoles.Admin,
                cancellationToken) <= 1)
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Không thể ngừng tài khoản Admin đang hoạt động cuối cùng.");
        }

        if (string.IsNullOrWhiteSpace(currentRole))
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Tài khoản chưa có vai trò hợp lệ.");
        }

        user.IsActive = newStatus;
        user.LockoutEnd = newStatus ? null : DateTimeOffset.MaxValue;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        user.UpdatedBy = actorUserId;

        var result = await userRepository.UpdateAccountAsync(
            user,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            currentRoles,
            currentRole,
            updateSecurityStamp: true,
            cancellationToken);

        if (!result.Succeeded)
        {
            return MapIdentityErrors(result, includePasswordField: false);
        }

        await WriteAuditAsync(
            actorUserId,
            newStatus ? "ActivateUser" : "DeactivateUser",
            user.Id,
            $"{(newStatus ? "Kích hoạt" : "Ngừng hoạt động")} tài khoản '{user.UserName}'.",
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return UserOperationResult.Success();
    }

    private async Task<Dictionary<string, string>> ValidateFormAsync(
        UserFormViewModel viewModel,
        string? excludedUserId,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        var userName = viewModel.UserName?.Trim() ?? string.Empty;
        var fullName = viewModel.FullName?.Trim() ?? string.Empty;
        var email = viewModel.Email?.Trim() ?? string.Empty;
        var roleName = NormalizeRoleName(viewModel.RoleName);

        if (userName.Length is < 3 or > 100 || !UserNameRegex().IsMatch(userName))
        {
            errors[nameof(viewModel.UserName)] =
                "Tên đăng nhập phải có từ 3 đến 100 ký tự và chỉ chứa chữ cái không dấu, chữ số hoặc . _ @ + -.";
        }
        else
        {
            var existingUser = await userRepository.FindByUserNameAsync(
                userName,
                cancellationToken);
            if (existingUser is not null && existingUser.Id != excludedUserId)
            {
                errors[nameof(viewModel.UserName)] = "Tên đăng nhập đã tồn tại.";
            }
        }

        if (fullName.Length is < 1 or > 150)
        {
            errors[nameof(viewModel.FullName)] =
                "Họ và tên là bắt buộc và không được vượt quá 150 ký tự.";
        }

        if (email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
        {
            errors[nameof(viewModel.Email)] = "Email không đúng định dạng.";
        }
        else
        {
            var existingUser = await userRepository.FindByEmailAsync(email, cancellationToken);
            if (existingUser is not null && existingUser.Id != excludedUserId)
            {
                errors[nameof(viewModel.Email)] = "Email đã được sử dụng.";
            }
        }

        if (!string.IsNullOrWhiteSpace(viewModel.PhoneNumber) &&
            (viewModel.PhoneNumber.Trim().Length > 20 ||
             !new PhoneAttribute().IsValid(viewModel.PhoneNumber.Trim())))
        {
            errors[nameof(viewModel.PhoneNumber)] =
                "Số điện thoại không đúng định dạng hoặc vượt quá 20 ký tự.";
        }

        if (roleName is null || !await RoleExistsAsync(roleName, cancellationToken))
        {
            errors[nameof(viewModel.RoleName)] = "Vai trò đã chọn không hợp lệ.";
        }

        return errors;
    }

    private async Task<UserOperationResult> ValidateProtectedAdminChangeAsync(
        ApplicationUser user,
        IReadOnlyCollection<string> currentRoles,
        string newRole,
        bool newIsActive,
        string actorUserId,
        CancellationToken cancellationToken)
    {
        if (user.Id == actorUserId && !newIsActive)
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Bạn không thể tự ngừng tài khoản của chính mình.");
        }

        if (user.Id == actorUserId &&
            (currentRoles.Count != 1 ||
             !currentRoles.Contains(newRole, StringComparer.OrdinalIgnoreCase)))
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Bạn không thể tự thay đổi vai trò của chính mình.");
        }

        var removesActiveAdmin =
            user.IsActive &&
            currentRoles.Contains(ApplicationRoles.Admin, StringComparer.OrdinalIgnoreCase) &&
            (!newIsActive ||
             !string.Equals(newRole, ApplicationRoles.Admin, StringComparison.OrdinalIgnoreCase));

        if (removesActiveAdmin &&
            await userRepository.CountActiveUsersInRoleAsync(
                ApplicationRoles.Admin,
                cancellationToken) <= 1)
        {
            return UserOperationResult.Failure(
                string.Empty,
                "Không thể ngừng hoạt động hoặc hạ quyền Admin cuối cùng.");
        }

        return UserOperationResult.Success();
    }

    private async Task<IReadOnlyList<UserRoleOptionViewModel>> BuildRoleOptionsAsync(
        CancellationToken cancellationToken)
    {
        var roles = await userRepository.GetRolesAsync(cancellationToken);
        var availableRoles = roles
            .Where(role => role.Name is not null)
            .Select(role => role.Name!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return ApplicationRoles.Names
            .Where(availableRoles.Contains)
            .Select(role => new UserRoleOptionViewModel
            {
                Name = role,
                DisplayName = role
            })
            .ToList();
    }

    private async Task<bool> RoleExistsAsync(
        string roleName,
        CancellationToken cancellationToken)
    {
        var roles = await userRepository.GetRolesAsync(cancellationToken);
        return roles.Any(role =>
            string.Equals(role.Name, roleName, StringComparison.OrdinalIgnoreCase));
    }

    private async Task WriteAuditAsync(
        string actorUserId,
        string action,
        string entityId,
        string details,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        await auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = actorUserId,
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

    private static UserListItemViewModel MapListItem(
        UserListRecord user,
        string currentUserId)
    {
        var roleName = user.RoleName ?? string.Empty;
        return new UserListItemViewModel
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            RoleName = roleName,
            RoleDisplayName = GetRoleDisplayName(roleName),
            IsActive = user.IsActive,
            IsCurrentUser = user.Id == currentUserId,
            CreatedAt = user.CreatedAt
        };
    }

    private static UserOperationResult MapIdentityErrors(
        IdentityResult result,
        bool includePasswordField)
    {
        var errors = result.Errors
            .GroupBy(error => GetIdentityErrorKey(error.Code, includePasswordField))
            .ToDictionary(
                group => group.Key,
                group => string.Join(" ", group.Select(error => error.Description)));

        return UserOperationResult.Failure(errors);
    }

    private static string GetIdentityErrorKey(
        string errorCode,
        bool includePasswordField)
    {
        if (errorCode.Contains("UserName", StringComparison.OrdinalIgnoreCase))
        {
            return nameof(UserFormViewModel.UserName);
        }

        if (errorCode.Contains("Email", StringComparison.OrdinalIgnoreCase))
        {
            return nameof(UserFormViewModel.Email);
        }

        if (includePasswordField &&
            errorCode.StartsWith("Password", StringComparison.OrdinalIgnoreCase))
        {
            return nameof(CreateUserViewModel.Password);
        }

        return string.Empty;
    }

    private static string? NormalizeRoleName(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            return null;
        }

        return ApplicationRoles.Names.FirstOrDefault(role =>
            string.Equals(role, roleName.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static string GetRoleDisplayName(string? roleName) =>
        string.IsNullOrWhiteSpace(roleName) ? "Chưa phân quyền" : roleName;

    private static string GetStatusDisplayName(bool isActive) =>
        isActive ? "Hoạt động" : "Ngừng hoạt động";

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeIpAddress(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return null;
        }

        var normalized = ipAddress.Trim();
        return normalized.Length <= 45 ? normalized : normalized[..45];
    }

    [GeneratedRegex(@"^[a-zA-Z0-9._@+\-]+$")]
    private static partial Regex UserNameRegex();
}
