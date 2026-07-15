using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Users;

public sealed class UserRepository(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    SignInManager<ApplicationUser> signInManager) : IUserRepository
{
    private const int DefaultPageSize = 10;
    private const int MaximumPageSize = 100;

    public async Task<IUserRepositoryTransaction> BeginTransactionAsync(
        string lockResource,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(lockResource);

        if (dbContext.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "A user repository transaction is already active.");
        }

        var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        try
        {
            var lockResult = await AcquireApplicationLockAsync(
                transaction,
                lockResource,
                cancellationToken);

            if (lockResult < 0)
            {
                throw new InvalidOperationException(
                    $"Unable to acquire the identity application lock. SQL Server result: {lockResult}.");
            }
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }

        return new UserRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<UserListRecord>> GetPagedAsync(
        UserQuery query,
        CancellationToken cancellationToken = default)
    {
        var pageSize = query.PageSize <= 0
            ? DefaultPageSize
            : Math.Min(query.PageSize, MaximumPageSize);
        var requestedPage = Math.Max(query.Page, 1);

        var userRoles = dbContext.Set<IdentityUserRole<string>>().AsNoTracking();
        var roles = dbContext.Roles.AsNoTracking();

        IQueryable<UserListRecord> users = dbContext.Users
            .AsNoTracking()
            .Where(user => !user.IsDeleted)
            .Select(user => new UserListRecord
            {
                Id = user.Id,
                UserName = user.UserName,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                RoleName = (
                    from userRole in userRoles
                    join role in roles on userRole.RoleId equals role.Id
                    where userRole.UserId == user.Id
                    orderby role.Name
                    select role.Name)
                    .FirstOrDefault()
            });

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            users = users.Where(user =>
                (user.UserName != null && user.UserName.Contains(searchTerm)) ||
                user.FullName.Contains(searchTerm) ||
                (user.Email != null && user.Email.Contains(searchTerm)));
        }

        if (!string.IsNullOrWhiteSpace(query.RoleName))
        {
            var roleName = query.RoleName.Trim();
            users = users.Where(user => user.RoleName == roleName);
        }

        if (query.IsActive.HasValue)
        {
            users = users.Where(user => user.IsActive == query.IsActive.Value);
        }

        var totalItems = await users.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)pageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(requestedPage, 1, totalPages);

        users = ApplySorting(users, query.SortBy, query.SortDescending);

        var items = await users
            .Skip((effectivePage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<UserListRecord>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = pageSize
        };
    }

    public Task<ApplicationUser?> FindByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.FindByIdAsync(id);
    }

    public Task<ApplicationUser?> FindByUserNameAsync(
        string userName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.FindByNameAsync(userName);
    }

    public Task<ApplicationUser?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.FindByEmailAsync(email);
    }

    public async Task<IReadOnlyList<IdentityRole>> GetRolesAsync(
        CancellationToken cancellationToken = default)
    {
        return await roleManager.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetCurrentRolesAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var roleNames = await userManager.GetRolesAsync(user);
        return roleNames.ToArray();
    }

    public async Task<int> CountActiveUsersInRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Database
            .SqlQuery<int>($"""
                SELECT COUNT(DISTINCT [u].[Id]) AS [Value]
                FROM [Users] AS [u] WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN [UserRoles] AS [ur] WITH (UPDLOCK, HOLDLOCK)
                    ON [u].[Id] = [ur].[UserId]
                INNER JOIN [Roles] AS [r] WITH (UPDLOCK, HOLDLOCK)
                    ON [ur].[RoleId] = [r].[Id]
                WHERE [u].[IsDeleted] = CAST(0 AS bit)
                  AND [u].[IsActive] = CAST(1 AS bit)
                  AND [r].[Name] = {roleName}
                """)
            .SingleAsync(cancellationToken);
    }

    public Task<IdentityResult> CreateAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.CreateAsync(user, password);
    }

    public async Task<IdentityResult> CreateWithRoleAsync(
        ApplicationUser user,
        string password,
        string roleName,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.CurrentTransaction is null
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            return createResult;
        }

        var roleResult = await userManager.AddToRoleAsync(user, roleName);
        if (!roleResult.Succeeded)
        {
            return roleResult;
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return IdentityResult.Success;
    }

    public Task<IdentityResult> UpdateAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.UpdateAsync(user);
    }

    public Task<IdentityResult> UpdateProfileAsync(
        ApplicationUser user,
        string userName,
        string email,
        string? phoneNumber,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        user.UserName = userName;
        user.NormalizedUserName = userManager.NormalizeName(userName);
        user.Email = email;
        user.NormalizedEmail = userManager.NormalizeEmail(email);
        user.EmailConfirmed = true;
        user.PhoneNumber = phoneNumber;

        return userManager.UpdateAsync(user);
    }

    public async Task<IdentityResult> UpdateAccountAsync(
        ApplicationUser user,
        string userName,
        string email,
        string? phoneNumber,
        IReadOnlyCollection<string> currentRoles,
        string roleName,
        bool updateSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.CurrentTransaction is null
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        user.UserName = userName;
        user.NormalizedUserName = userManager.NormalizeName(userName);
        user.Email = email;
        user.NormalizedEmail = userManager.NormalizeEmail(email);
        user.EmailConfirmed = true;
        user.PhoneNumber = phoneNumber;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return updateResult;
        }

        var rolesToRemove = currentRoles
            .Where(currentRole => !string.Equals(
                currentRole,
                roleName,
                StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (rolesToRemove.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                return removeResult;
            }
        }

        if (!currentRoles.Contains(roleName, StringComparer.OrdinalIgnoreCase))
        {
            var addResult = await userManager.AddToRoleAsync(user, roleName);
            if (!addResult.Succeeded)
            {
                return addResult;
            }
        }

        if (updateSecurityStamp)
        {
            var stampResult = await userManager.UpdateSecurityStampAsync(user);
            if (!stampResult.Succeeded)
            {
                return stampResult;
            }
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return IdentityResult.Success;
    }

    public Task<IdentityResult> SetUserNameAsync(
        ApplicationUser user,
        string userName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.SetUserNameAsync(user, userName);
    }

    public Task<IdentityResult> SetEmailAsync(
        ApplicationUser user,
        string email,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.SetEmailAsync(user, email);
    }

    public Task<IdentityResult> SetPhoneNumberAsync(
        ApplicationUser user,
        string? phoneNumber,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.SetPhoneNumberAsync(user, phoneNumber);
    }

    public Task<IdentityResult> AddRoleAsync(
        ApplicationUser user,
        string roleName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.AddToRoleAsync(user, roleName);
    }

    public Task<IdentityResult> RemoveRolesAsync(
        ApplicationUser user,
        IEnumerable<string> roleNames,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.RemoveFromRolesAsync(user, roleNames);
    }

    public Task<IdentityResult> UpdateSecurityStampAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.UpdateSecurityStampAsync(user);
    }

    public Task<IdentityResult> ChangePasswordAsync(
        ApplicationUser user,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return userManager.ChangePasswordAsync(user, currentPassword, newPassword);
    }

    public Task<SignInResult> PasswordSignInAsync(
        ApplicationUser user,
        string password,
        bool isPersistent,
        bool lockoutOnFailure,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return signInManager.PasswordSignInAsync(
            user,
            password,
            isPersistent,
            lockoutOnFailure);
    }

    public Task RefreshSignInAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return signInManager.RefreshSignInAsync(user);
    }

    public Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return signInManager.SignOutAsync();
    }

    private static IQueryable<UserListRecord> ApplySorting(
        IQueryable<UserListRecord> query,
        string? sortBy,
        bool descending)
    {
        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant();

        IOrderedQueryable<UserListRecord> sortedQuery = (normalizedSortBy, descending) switch
        {
            ("username", false) => query.OrderBy(user => user.UserName),
            ("username", true) => query.OrderByDescending(user => user.UserName),
            ("email", false) => query.OrderBy(user => user.Email),
            ("email", true) => query.OrderByDescending(user => user.Email),
            ("role", false) => query.OrderBy(user => user.RoleName),
            ("role", true) => query.OrderByDescending(user => user.RoleName),
            ("isactive", false) => query.OrderBy(user => user.IsActive),
            ("isactive", true) => query.OrderByDescending(user => user.IsActive),
            ("createdat", false) => query.OrderBy(user => user.CreatedAt),
            ("createdat", true) => query.OrderByDescending(user => user.CreatedAt),
            ("fullname", true) => query.OrderByDescending(user => user.FullName),
            _ => query.OrderBy(user => user.FullName)
        };

        return sortedQuery.ThenBy(user => user.Id);
    }

    private static async Task<int> AcquireApplicationLockAsync(
        IDbContextTransaction transaction,
        string lockResource,
        CancellationToken cancellationToken)
    {
        var connection = transaction.GetDbTransaction().Connection
            ?? throw new InvalidOperationException(
                "The identity transaction does not have an active database connection.");

        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;
            SELECT @result;
            """;

        var resourceParameter = command.CreateParameter();
        resourceParameter.ParameterName = "@resource";
        resourceParameter.DbType = DbType.String;
        resourceParameter.Size = 255;
        resourceParameter.Value = lockResource.Length <= 255
            ? lockResource
            : lockResource[..255];
        command.Parameters.Add(resourceParameter);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result is DBNull)
        {
            throw new InvalidOperationException(
                "SQL Server did not return an identity application lock result.");
        }

        return Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class UserRepositoryTransaction(IDbContextTransaction transaction)
        : IUserRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
