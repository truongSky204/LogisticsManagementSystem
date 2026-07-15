using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Trips;

public sealed class TripRepository(ApplicationDbContext dbContext) : ITripRepository
{
    public async Task<ITripRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new TripRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<Trip>> GetPagedAsync(
        TripQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Trip> trips = dbContext.Trips
            .AsNoTracking()
            .Include(trip => trip.TransportOrder)
                .ThenInclude(order => order.Customer)
            .Include(trip => trip.Vehicle)
            .Include(trip => trip.Driver)
            .Include(trip => trip.TransportRoute);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            trips = trips.Where(trip =>
                trip.TripCode.Contains(searchTerm) ||
                trip.TransportOrder.OrderCode.Contains(searchTerm) ||
                trip.TransportOrder.Customer.Name.Contains(searchTerm) ||
                trip.Vehicle.LicensePlate.Contains(searchTerm) ||
                trip.Driver.FullName.Contains(searchTerm));
        }

        if (query.Status.HasValue)
        {
            trips = trips.Where(trip => trip.Status == query.Status.Value);
        }

        if (query.CreatedFrom.HasValue)
        {
            trips = trips.Where(trip => trip.CreatedAt >= query.CreatedFrom.Value);
        }

        if (query.CreatedToExclusive.HasValue)
        {
            trips = trips.Where(trip =>
                trip.CreatedAt < query.CreatedToExclusive.Value);
        }

        var totalItems = await trips.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        trips = ApplySorting(trips, query.SortBy, query.SortDescending);

        var items = await trips
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Trip>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<Trip?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Trip> query = dbContext.Trips
            .Include(trip => trip.TransportOrder)
                .ThenInclude(order => order.Customer)
            .Include(trip => trip.Vehicle)
            .Include(trip => trip.Driver)
            .Include(trip => trip.TransportRoute);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            trip => trip.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<TripOrderReference>> GetEligibleOrderReferencesAsync(
        DateTime today,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TransportOrders
            .AsNoTracking()
            .Where(order =>
                (order.Status == TransportOrderStatus.Confirmed ||
                 order.Status == TransportOrderStatus.AwaitingPickup ||
                 order.Status == TransportOrderStatus.PickingUp ||
                 order.Status == TransportOrderStatus.InTransit) &&
                order.Vehicle.Status == VehicleStatus.Available &&
                order.Vehicle.RegistrationExpiryDate >= today &&
                order.Driver.Status == DriverStatus.Available &&
                order.Driver.LicenseExpiryDate >= today &&
                !dbContext.Trips.Any(trip =>
                    trip.TransportOrderId == order.Id &&
                    trip.Status != TripStatus.Cancelled) &&
                !dbContext.Trips.Any(trip =>
                    trip.VehicleId == order.VehicleId &&
                    (trip.Status == TripStatus.NotStarted ||
                     trip.Status == TripStatus.InProgress)) &&
                !dbContext.Trips.Any(trip =>
                    trip.DriverId == order.DriverId &&
                    (trip.Status == TripStatus.NotStarted ||
                     trip.Status == TripStatus.InProgress)))
            .OrderBy(order => order.OrderCode)
            .Select(order => new TripOrderReference(
                order.Id,
                order.OrderCode,
                order.Customer.Name,
                order.VehicleId,
                $"{order.Vehicle.VehicleCode} - {order.Vehicle.LicensePlate}",
                order.DriverId,
                $"{order.Driver.DriverCode} - {order.Driver.FullName}"))
            .ToListAsync(cancellationToken);
    }

    public Task<TripOrderAssignment?> GetOrderAssignmentAsync(
        int transportOrderId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.TransportOrders
            .AsNoTracking()
            .Where(order => order.Id == transportOrderId)
            .Select(order => new TripOrderAssignment(
                order.Id,
                order.OrderCode,
                order.Customer.Name,
                order.Status,
                order.VehicleId,
                $"{order.Vehicle.VehicleCode} - {order.Vehicle.LicensePlate}",
                order.Vehicle.Status,
                order.Vehicle.RegistrationExpiryDate,
                order.DriverId,
                $"{order.Driver.DriverCode} - {order.Driver.FullName}",
                order.Driver.Status,
                order.Driver.LicenseExpiryDate,
                dbContext.Trips.Any(trip =>
                    trip.TransportOrderId == order.Id &&
                    trip.Status != TripStatus.Cancelled),
                dbContext.Trips.Any(trip =>
                    trip.VehicleId == order.VehicleId &&
                    (trip.Status == TripStatus.NotStarted ||
                     trip.Status == TripStatus.InProgress)),
                dbContext.Trips.Any(trip =>
                    trip.DriverId == order.DriverId &&
                    (trip.Status == TripStatus.NotStarted ||
                     trip.Status == TripStatus.InProgress))))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TripRouteReference>> GetRouteReferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TransportRoutes
            .AsNoTracking()
            .OrderBy(route => route.Origin)
            .ThenBy(route => route.Destination)
            .Select(route => new TripRouteReference(
                route.Id,
                route.Origin,
                route.Destination,
                route.DistanceKilometers))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> RouteExistsAsync(
        int transportRouteId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.TransportRoutes
            .AsNoTracking()
            .AnyAsync(
                route => route.Id == transportRouteId,
                cancellationToken);
    }

    public Task<bool> TripCodeExistsAsync(
        string tripCode,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Trips
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(trip => trip.TripCode == tripCode, cancellationToken);
    }

    public Task<bool> HasVehicleConflictAsync(
        int vehicleId,
        int excludedTripId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Trips
            .AsNoTracking()
            .AnyAsync(
                trip =>
                    trip.Id != excludedTripId &&
                    trip.VehicleId == vehicleId &&
                    (trip.Status == TripStatus.NotStarted ||
                     trip.Status == TripStatus.InProgress),
                cancellationToken);
    }

    public Task<bool> HasDriverConflictAsync(
        int driverId,
        int excludedTripId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Trips
            .AsNoTracking()
            .AnyAsync(
                trip =>
                    trip.Id != excludedTripId &&
                    trip.DriverId == driverId &&
                    (trip.Status == TripStatus.NotStarted ||
                     trip.Status == TripStatus.InProgress),
                cancellationToken);
    }

    public Task AddAsync(
        Trip trip,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Trips.AddAsync(trip, cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Trip> ApplySorting(
        IQueryable<Trip> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<Trip> sortedQuery = (sortBy, descending) switch
        {
            ("tripCode", false) => query.OrderBy(trip => trip.TripCode),
            ("tripCode", true) => query.OrderByDescending(trip => trip.TripCode),
            ("order", false) => query.OrderBy(trip => trip.TransportOrder.OrderCode),
            ("order", true) => query.OrderByDescending(trip => trip.TransportOrder.OrderCode),
            ("vehicle", false) => query.OrderBy(trip => trip.Vehicle.LicensePlate),
            ("vehicle", true) => query.OrderByDescending(trip => trip.Vehicle.LicensePlate),
            ("driver", false) => query.OrderBy(trip => trip.Driver.FullName),
            ("driver", true) => query.OrderByDescending(trip => trip.Driver.FullName),
            ("route", false) => query.OrderBy(trip => trip.TransportRoute.Origin),
            ("route", true) => query.OrderByDescending(trip => trip.TransportRoute.Origin),
            ("status", false) => query.OrderBy(trip => trip.Status),
            ("status", true) => query.OrderByDescending(trip => trip.Status),
            ("startedAt", false) => query.OrderBy(trip => trip.StartedAt),
            ("startedAt", true) => query.OrderByDescending(trip => trip.StartedAt),
            ("endedAt", false) => query.OrderBy(trip => trip.EndedAt),
            ("endedAt", true) => query.OrderByDescending(trip => trip.EndedAt),
            ("createdAt", false) => query.OrderBy(trip => trip.CreatedAt),
            _ => query.OrderByDescending(trip => trip.CreatedAt)
        };

        return sortedQuery.ThenByDescending(trip => trip.Id);
    }

    private sealed class TripRepositoryTransaction(
        IDbContextTransaction transaction) : ITripRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
