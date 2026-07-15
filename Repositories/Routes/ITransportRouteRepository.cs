using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Routes;

public interface ITransportRouteRepository
{
    Task<ITransportRouteRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<TransportRoute>> GetPagedAsync(
        TransportRouteQuery query,
        CancellationToken cancellationToken = default);

    Task<TransportRoute?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TransportRoute route,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ITransportRouteRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class TransportRouteQuery
{
    public string? SearchTerm { get; init; }
    public string SortBy { get; init; } = "origin";
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
