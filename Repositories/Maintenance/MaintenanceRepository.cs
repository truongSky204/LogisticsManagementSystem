using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Maintenance;

public sealed class MaintenanceRepository(ApplicationDbContext dbContext)
    : IMaintenanceRepository
{
    public async Task<IMaintenanceRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new MaintenanceRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<MaintenanceRecord>> GetPagedAsync(
        MaintenanceQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<MaintenanceRecord> records = dbContext.MaintenanceRecords
            .AsNoTracking()
            .Include(record => record.Vehicle);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            records = records.Where(record =>
                record.MaintenanceType.Contains(searchTerm) ||
                record.Vehicle.VehicleCode.Contains(searchTerm) ||
                record.Vehicle.LicensePlate.Contains(searchTerm));
        }

        if (query.VehicleId.HasValue)
        {
            records = records.Where(record => record.VehicleId == query.VehicleId.Value);
        }

        if (query.Status.HasValue)
        {
            records = records.Where(record => record.Status == query.Status.Value);
        }

        if (query.DateFrom.HasValue)
        {
            records = records.Where(record =>
                record.MaintenanceDate >= query.DateFrom.Value);
        }

        if (query.DateTo.HasValue)
        {
            records = records.Where(record =>
                record.MaintenanceDate <= query.DateTo.Value);
        }

        var totalItems = await records.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        records = ApplySorting(records, query.SortBy, query.SortDescending);

        var items = await records
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<MaintenanceRecord>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<MaintenanceRecord?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<MaintenanceRecord> query = dbContext.MaintenanceRecords
            .Include(record => record.Vehicle);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            record => record.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<MaintenanceVehicleReference>> GetVehicleReferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Vehicles
            .AsNoTracking()
            .OrderBy(vehicle => vehicle.VehicleCode)
            .ThenBy(vehicle => vehicle.LicensePlate)
            .Select(vehicle => new MaintenanceVehicleReference(
                vehicle.Id,
                vehicle.VehicleCode,
                vehicle.LicensePlate,
                vehicle.Status))
            .ToListAsync(cancellationToken);
    }

    public async Task<Vehicle?> GetVehicleByIdAsync(
        int vehicleId,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Vehicle> query = dbContext.Vehicles;
        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            vehicle => vehicle.Id == vehicleId,
            cancellationToken);
    }

    public Task<bool> HasActiveTripAsync(
        int vehicleId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Trips
            .AsNoTracking()
            .AnyAsync(
                trip =>
                    trip.VehicleId == vehicleId &&
                    (trip.Status == TripStatus.NotStarted ||
                     trip.Status == TripStatus.InProgress),
                cancellationToken);
    }

    public Task<bool> HasOtherInProgressRecordAsync(
        int vehicleId,
        int? excludedRecordId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.MaintenanceRecords
            .AsNoTracking()
            .AnyAsync(
                record =>
                    record.VehicleId == vehicleId &&
                    record.Status == MaintenanceStatus.InProgress &&
                    (!excludedRecordId.HasValue || record.Id != excludedRecordId.Value),
                cancellationToken);
    }

    public Task AddAsync(
        MaintenanceRecord record,
        CancellationToken cancellationToken = default)
    {
        return dbContext.MaintenanceRecords
            .AddAsync(record, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<MaintenanceRecord> ApplySorting(
        IQueryable<MaintenanceRecord> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<MaintenanceRecord> sortedQuery = (sortBy, descending) switch
        {
            ("vehicle", false) => query.OrderBy(record => record.Vehicle.VehicleCode),
            ("vehicle", true) => query.OrderByDescending(record => record.Vehicle.VehicleCode),
            ("maintenanceType", false) => query.OrderBy(record => record.MaintenanceType),
            ("maintenanceType", true) => query.OrderByDescending(record => record.MaintenanceType),
            ("maintenanceDate", false) => query.OrderBy(record => record.MaintenanceDate),
            ("cost", false) => query.OrderBy(record => record.Cost),
            ("cost", true) => query.OrderByDescending(record => record.Cost),
            ("status", false) => query.OrderBy(record => record.Status),
            ("status", true) => query.OrderByDescending(record => record.Status),
            _ => query.OrderByDescending(record => record.MaintenanceDate)
        };

        return sortedQuery.ThenByDescending(record => record.Id);
    }

    private sealed class MaintenanceRepositoryTransaction(
        IDbContextTransaction transaction) : IMaintenanceRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
