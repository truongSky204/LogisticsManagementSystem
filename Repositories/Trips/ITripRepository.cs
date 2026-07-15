using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Trips;

public interface ITripRepository
{
    Task<ITripRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<Trip>> GetPagedAsync(
        TripQuery query,
        CancellationToken cancellationToken = default);

    Task<Trip?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TripOrderReference>> GetEligibleOrderReferencesAsync(
        DateTime today,
        CancellationToken cancellationToken = default);

    Task<TripOrderAssignment?> GetOrderAssignmentAsync(
        int transportOrderId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TripRouteReference>> GetRouteReferencesAsync(
        CancellationToken cancellationToken = default);

    Task<bool> RouteExistsAsync(
        int transportRouteId,
        CancellationToken cancellationToken = default);

    Task<bool> TripCodeExistsAsync(
        string tripCode,
        CancellationToken cancellationToken = default);

    Task<bool> HasVehicleConflictAsync(
        int vehicleId,
        int excludedTripId,
        CancellationToken cancellationToken = default);

    Task<bool> HasDriverConflictAsync(
        int driverId,
        int excludedTripId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Trip trip, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ITripRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class TripQuery
{
    public string? SearchTerm { get; init; }
    public TripStatus? Status { get; init; }
    public DateTimeOffset? CreatedFrom { get; init; }
    public DateTimeOffset? CreatedToExclusive { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public bool SortDescending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record TripOrderReference(
    int Id,
    string OrderCode,
    string CustomerName,
    int VehicleId,
    string VehicleDisplayName,
    int DriverId,
    string DriverDisplayName);

public sealed record TripOrderAssignment(
    int Id,
    string OrderCode,
    string CustomerName,
    TransportOrderStatus OrderStatus,
    int VehicleId,
    string VehicleDisplayName,
    VehicleStatus VehicleStatus,
    DateTime RegistrationExpiryDate,
    int DriverId,
    string DriverDisplayName,
    DriverStatus DriverStatus,
    DateTime LicenseExpiryDate,
    bool HasOrderTripConflict,
    bool HasVehicleConflict,
    bool HasDriverConflict);

public sealed record TripRouteReference(
    int Id,
    string Origin,
    string Destination,
    decimal DistanceKilometers);
