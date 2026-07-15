using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Repositories.AuditLogs;

public sealed class AuditLogRepository(ApplicationDbContext dbContext)
    : IAuditLogRepository
{
    public Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<AuditLog>()
            .AddAsync(auditLog, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
