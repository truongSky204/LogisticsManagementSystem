using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Fuel;

public sealed class FuelTransactionRepository(ApplicationDbContext dbContext)
    : IFuelTransactionRepository
{
    public async Task<IFuelRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new FuelRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<FuelTransaction>> GetPagedAsync(
        FuelTransactionQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<FuelTransaction> transactions = dbContext.FuelTransactions
            .AsNoTracking()
            .Include(transaction => transaction.Vehicle)
            .Include(transaction => transaction.Driver);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            transactions = transactions.Where(transaction =>
                transaction.Vehicle.VehicleCode.Contains(searchTerm) ||
                transaction.Vehicle.LicensePlate.Contains(searchTerm) ||
                transaction.Driver.DriverCode.Contains(searchTerm) ||
                transaction.Driver.FullName.Contains(searchTerm));
        }

        if (query.VehicleId.HasValue)
        {
            transactions = transactions.Where(transaction =>
                transaction.VehicleId == query.VehicleId.Value);
        }

        if (query.DriverId.HasValue)
        {
            transactions = transactions.Where(transaction =>
                transaction.DriverId == query.DriverId.Value);
        }

        if (query.CreatedFrom.HasValue)
        {
            transactions = transactions.Where(transaction =>
                transaction.CreatedAt >= query.CreatedFrom.Value);
        }

        if (query.CreatedToExclusive.HasValue)
        {
            transactions = transactions.Where(transaction =>
                transaction.CreatedAt < query.CreatedToExclusive.Value);
        }

        var totalItems = await transactions.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        transactions = ApplySorting(
            transactions,
            query.SortBy,
            query.SortDescending);

        var items = await transactions
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<FuelTransaction>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<FuelTransaction?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<FuelTransaction> query = dbContext.FuelTransactions
            .Include(transaction => transaction.Vehicle)
            .Include(transaction => transaction.Driver);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            transaction => transaction.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<FuelReference>> GetVehicleReferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Vehicles
            .AsNoTracking()
            .OrderBy(vehicle => vehicle.VehicleCode)
            .ThenBy(vehicle => vehicle.LicensePlate)
            .Select(vehicle => new FuelReference(
                vehicle.Id,
                $"{vehicle.VehicleCode} - {vehicle.LicensePlate}"))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FuelReference>> GetDriverReferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Drivers
            .AsNoTracking()
            .OrderBy(driver => driver.DriverCode)
            .ThenBy(driver => driver.FullName)
            .Select(driver => new FuelReference(
                driver.Id,
                $"{driver.DriverCode} - {driver.FullName}"))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> VehicleExistsAsync(
        int vehicleId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Vehicles
            .AsNoTracking()
            .AnyAsync(vehicle => vehicle.Id == vehicleId, cancellationToken);
    }

    public Task<bool> DriverExistsAsync(
        int driverId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Drivers
            .AsNoTracking()
            .AnyAsync(driver => driver.Id == driverId, cancellationToken);
    }

    public Task AddAsync(
        FuelTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        return dbContext.FuelTransactions
            .AddAsync(transaction, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<FuelTransaction> ApplySorting(
        IQueryable<FuelTransaction> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<FuelTransaction> sortedQuery = (sortBy, descending) switch
        {
            ("vehicle", false) => query.OrderBy(transaction => transaction.Vehicle.VehicleCode),
            ("vehicle", true) => query.OrderByDescending(transaction => transaction.Vehicle.VehicleCode),
            ("driver", false) => query.OrderBy(transaction => transaction.Driver.FullName),
            ("driver", true) => query.OrderByDescending(transaction => transaction.Driver.FullName),
            ("liters", false) => query.OrderBy(transaction => transaction.Liters),
            ("liters", true) => query.OrderByDescending(transaction => transaction.Liters),
            ("unitPrice", false) => query.OrderBy(transaction => transaction.UnitPrice),
            ("unitPrice", true) => query.OrderByDescending(transaction => transaction.UnitPrice),
            ("totalAmount", false) => query.OrderBy(transaction => transaction.TotalAmount),
            ("totalAmount", true) => query.OrderByDescending(transaction => transaction.TotalAmount),
            ("createdAt", false) => query.OrderBy(transaction => transaction.CreatedAt),
            _ => query.OrderByDescending(transaction => transaction.CreatedAt)
        };

        return sortedQuery.ThenByDescending(transaction => transaction.Id);
    }

    private sealed class FuelRepositoryTransaction(
        IDbContextTransaction transaction) : IFuelRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
