using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Users;

namespace TransportLogisticsManagement.Data.Identity;

public sealed class IdentityDataSeeder(
    IUserRepository userRepository,
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<IdentitySeedOptions> seedOptions,
    ILogger<IdentityDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync(cancellationToken);
        await SeedAdministratorAsync(seedOptions.Value, cancellationToken);
    }

    private async Task SeedRolesAsync(CancellationToken cancellationToken)
    {
        foreach (var definition in ApplicationRoles.Definitions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await roleManager.RoleExistsAsync(definition.Name))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole
            {
                Id = definition.Id,
                Name = definition.Name,
                ConcurrencyStamp = $"{definition.Id}-v1"
            });

            if (!result.Succeeded &&
                !await roleManager.RoleExistsAsync(definition.Name))
            {
                ThrowSeedFailure($"role '{definition.Name}'", result);
            }
        }
    }

    private async Task SeedAdministratorAsync(
        IdentitySeedOptions options,
        CancellationToken cancellationToken)
    {
        var hasAnyAdminSetting =
            !string.IsNullOrWhiteSpace(options.AdminEmail) ||
            !string.IsNullOrWhiteSpace(options.AdminPassword) ||
            !string.IsNullOrWhiteSpace(options.AdminFullName);

        if (!hasAnyAdminSetting)
        {
            logger.LogInformation(
                "Identity administrator seed was skipped because no configuration was provided.");
            return;
        }

        if (string.IsNullOrWhiteSpace(options.AdminEmail) ||
            string.IsNullOrWhiteSpace(options.AdminPassword) ||
            string.IsNullOrWhiteSpace(options.AdminFullName))
        {
            throw new InvalidOperationException(
                "IdentitySeed must provide AdminEmail, AdminPassword, and AdminFullName together.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var email = options.AdminEmail.Trim();
        var normalizedEmail = userManager.NormalizeEmail(email);
        await using var transaction = await userRepository.BeginTransactionAsync(
            IdentityLockResources.Users,
            cancellationToken);

        var administrator = await userManager.Users
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                user => user.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (administrator is not null)
        {
            var currentRoles = await userManager.GetRolesAsync(administrator);
            if (administrator.IsDeleted ||
                !administrator.IsActive ||
                currentRoles.Count != 1 ||
                !currentRoles.Contains(ApplicationRoles.Admin, StringComparer.OrdinalIgnoreCase))
            {
                logger.LogWarning(
                    "The configured seed administrator already exists but is inactive, deleted, or no longer has exactly the Admin role. The seed process did not modify it.");
            }

            await transaction.CommitAsync(cancellationToken);
            return;
        }

        administrator = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = options.AdminFullName.Trim(),
            IsActive = true,
            LockoutEnabled = true,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "identity-seed"
        };

        var createResult = await userManager.CreateAsync(
            administrator,
            options.AdminPassword);

        if (!createResult.Succeeded)
        {
            ThrowSeedFailure("administrator account", createResult);
        }

        var roleResult = await userManager.AddToRoleAsync(
            administrator,
            ApplicationRoles.Admin);

        if (!roleResult.Succeeded)
        {
            ThrowSeedFailure("administrator role assignment", roleResult);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static void ThrowSeedFailure(string subject, IdentityResult result)
    {
        var descriptions = string.Join(
            "; ",
            result.Errors.Select(error => error.Description));

        throw new InvalidOperationException(
            $"Unable to seed {subject}: {descriptions}");
    }
}
