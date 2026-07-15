using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Warehouses;

public sealed class WarehouseRepository(ApplicationDbContext dbContext)
    : IWarehouseRepository
{
    public async Task<IWarehouseRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new WarehouseRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<Warehouse>> GetPagedAsync(
        WarehouseQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Warehouse> warehouses = dbContext.Set<Warehouse>()
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            warehouses = warehouses.Where(warehouse =>
                warehouse.Name.Contains(searchTerm) ||
                warehouse.Address.Contains(searchTerm) ||
                warehouse.ManagerName.Contains(searchTerm));
        }

        var totalItems = await warehouses.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        warehouses = ApplySorting(
            warehouses,
            query.SortBy,
            query.SortDescending);

        var items = await warehouses
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Warehouse>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<Warehouse?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Warehouse> query = dbContext.Set<Warehouse>();

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            warehouse => warehouse.Id == id,
            cancellationToken);
    }

    public Task AddAsync(
        Warehouse warehouse,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<Warehouse>()
            .AddAsync(warehouse, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Warehouse> ApplySorting(
        IQueryable<Warehouse> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<Warehouse> sortedQuery = (sortBy, descending) switch
        {
            ("address", false) => query.OrderBy(warehouse => warehouse.Address),
            ("address", true) => query.OrderByDescending(warehouse => warehouse.Address),
            ("capacity", false) => query.OrderBy(warehouse => warehouse.Capacity),
            ("capacity", true) => query.OrderByDescending(warehouse => warehouse.Capacity),
            ("managerName", false) => query.OrderBy(warehouse => warehouse.ManagerName),
            ("managerName", true) => query.OrderByDescending(warehouse => warehouse.ManagerName),
            ("name", true) => query.OrderByDescending(warehouse => warehouse.Name),
            _ => query.OrderBy(warehouse => warehouse.Name)
        };

        return sortedQuery
            .ThenBy(warehouse => warehouse.Address)
            .ThenBy(warehouse => warehouse.Id);
    }

    private sealed class WarehouseRepositoryTransaction(
        IDbContextTransaction transaction) : IWarehouseRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
