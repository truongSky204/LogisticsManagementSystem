namespace TransportLogisticsManagement.Repositories.AuditActors;

public interface IAuditActorRepository
{
    Task<IReadOnlyList<AuditActorRecord>> GetByIdentifiersAsync(
        IReadOnlyCollection<string> identifiers,
        CancellationToken cancellationToken = default);
}

public sealed record AuditActorRecord(
    string Id,
    string? UserName,
    string FullName);
