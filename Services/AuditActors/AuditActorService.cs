using TransportLogisticsManagement.Repositories.AuditActors;

namespace TransportLogisticsManagement.Services.AuditActors;

public sealed class AuditActorService(
    IAuditActorRepository auditActorRepository) : IAuditActorService
{
    public async Task<AuditActorDisplayNames> ResolveAsync(
        string? createdBy,
        string? updatedBy,
        CancellationToken cancellationToken = default)
    {
        var identifiers = new[] { createdBy, updatedBy }
            .Where(identifier => !string.IsNullOrWhiteSpace(identifier))
            .Select(identifier => identifier!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var users = await auditActorRepository.GetByIdentifiersAsync(
            identifiers,
            cancellationToken);
        var displayNames = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var user in users)
        {
            var displayName = string.IsNullOrWhiteSpace(user.FullName)
                ? user.UserName ?? "Tài khoản không xác định"
                : user.FullName.Trim();
            displayNames[user.Id] = displayName;
            if (!string.IsNullOrWhiteSpace(user.UserName))
            {
                displayNames[user.UserName] = displayName;
            }
        }

        return new AuditActorDisplayNames(
            ResolveIdentifier(createdBy, displayNames, "Hệ thống")!,
            ResolveIdentifier(updatedBy, displayNames, null));
    }

    private static string? ResolveIdentifier(
        string? identifier,
        IReadOnlyDictionary<string, string> displayNames,
        string? emptyValue)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return emptyValue;
        }

        var normalized = identifier.Trim();
        if (string.Equals(normalized, "system", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "identity-seed", StringComparison.OrdinalIgnoreCase))
        {
            return "Hệ thống";
        }

        if (displayNames.TryGetValue(normalized, out var displayName))
        {
            return displayName;
        }

        return Guid.TryParse(normalized, out _)
            ? "Tài khoản không còn tồn tại"
            : normalized;
    }
}
