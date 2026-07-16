namespace TransportLogisticsManagement.Services.AuditActors;

public interface IAuditActorService
{
    Task<AuditActorDisplayNames> ResolveAsync(
        string? createdBy,
        string? updatedBy,
        CancellationToken cancellationToken = default);
}

public sealed record AuditActorDisplayNames(
    string CreatedBy,
    string? UpdatedBy);
