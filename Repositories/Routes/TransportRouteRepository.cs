using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Routes;

public sealed class TransportRouteRepository(ApplicationDbContext dbContext)
    : ITransportRouteRepository
{
    public async Task<ITransportRouteRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new TransportRouteRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<TransportRoute>> GetPagedAsync(
        TransportRouteQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TransportRoute> routes = dbContext.Set<TransportRoute>()
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            routes = routes.Where(route =>
                route.Origin.Contains(searchTerm) ||
                route.Destination.Contains(searchTerm));
        }

        var totalItems = await routes.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        routes = ApplySorting(routes, query.SortBy, query.SortDescending);

        var items = await routes
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TransportRoute>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<TransportRoute?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TransportRoute> query = dbContext.Set<TransportRoute>();

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            route => route.Id == id,
            cancellationToken);
    }

    public Task AddAsync(
        TransportRoute route,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<TransportRoute>()
            .AddAsync(route, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<TransportRoute> ApplySorting(
        IQueryable<TransportRoute> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<TransportRoute> sortedQuery = (sortBy, descending) switch
        {
            ("destination", false) => query.OrderBy(route => route.Destination),
            ("destination", true) => query.OrderByDescending(route => route.Destination),
            ("distance", false) => query.OrderBy(route => route.DistanceKilometers),
            ("distance", true) => query.OrderByDescending(route => route.DistanceKilometers),
            ("duration", false) => query.OrderBy(route => route.EstimatedDurationMinutes),
            ("duration", true) => query.OrderByDescending(route => route.EstimatedDurationMinutes),
            ("cost", false) => query.OrderBy(route => route.EstimatedCost),
            ("cost", true) => query.OrderByDescending(route => route.EstimatedCost),
            ("origin", true) => query.OrderByDescending(route => route.Origin),
            _ => query.OrderBy(route => route.Origin)
        };

        return sortedQuery
            .ThenBy(route => route.Destination)
            .ThenBy(route => route.Id);
    }

    private sealed class TransportRouteRepositoryTransaction(
        IDbContextTransaction transaction) : ITransportRouteRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
