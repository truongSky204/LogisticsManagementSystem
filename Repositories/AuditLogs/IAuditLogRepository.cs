using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Repositories.AuditLogs;

public interface IAuditLogRepository
{
    Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
