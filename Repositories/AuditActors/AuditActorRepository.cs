using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Data;

namespace TransportLogisticsManagement.Repositories.AuditActors;

public sealed class AuditActorRepository(ApplicationDbContext dbContext)
    : IAuditActorRepository
{
    public async Task<IReadOnlyList<AuditActorRecord>> GetByIdentifiersAsync(
        IReadOnlyCollection<string> identifiers,
        CancellationToken cancellationToken = default)
    {
        if (identifiers.Count == 0)
        {
            return [];
        }

        return await dbContext.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(user =>
                identifiers.Contains(user.Id) ||
                (user.UserName != null && identifiers.Contains(user.UserName)))
            .Select(user => new AuditActorRecord(
                user.Id,
                user.UserName,
                user.FullName))
            .ToListAsync(cancellationToken);
    }
}
