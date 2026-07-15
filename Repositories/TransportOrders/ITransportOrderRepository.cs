using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.TransportOrders;

public interface ITransportOrderRepository
{
    Task<ITransportOrderRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<TransportOrder>> GetPagedAsync(
        TransportOrderQuery query,
        CancellationToken cancellationToken = default);

    Task<TransportOrder?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerOrderReference>> GetCustomerReferencesAsync(
        int? retainedCustomerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VehicleOrderReference>> GetVehicleReferencesAsync(
        int? retainedVehicleId,
        DateTime today,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DriverOrderReference>> GetDriverReferencesAsync(
        int? retainedDriverId,
        DateTime today,
        CancellationToken cancellationToken = default);

    Task<bool> CustomerCanBeAssignedAsync(
        int customerId,
        int? retainedCustomerId,
        CancellationToken cancellationToken = default);

    Task<bool> VehicleCanBeAssignedAsync(
        int vehicleId,
        int? retainedVehicleId,
        DateTime today,
        CancellationToken cancellationToken = default);

    Task<bool> DriverCanBeAssignedAsync(
        int driverId,
        int? retainedDriverId,
        DateTime today,
        CancellationToken cancellationToken = default);

    Task<bool> OrderCodeExistsAsync(
        string orderCode,
        int? excludedOrderId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TransportOrder order,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ITransportOrderRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class TransportOrderQuery
{
    public string? SearchTerm { get; init; }
    public TransportOrderStatus? Status { get; init; }
    public PaymentStatus? PaymentStatus { get; init; }
    public DateTimeOffset? CreatedFrom { get; init; }
    public DateTimeOffset? CreatedToExclusive { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public bool SortDescending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record CustomerOrderReference(
    int Id,
    string CustomerCode,
    string Name,
    bool IsCurrentlyEligible);

public sealed record VehicleOrderReference(
    int Id,
    string VehicleCode,
    string LicensePlate,
    bool IsCurrentlyEligible);

public sealed record DriverOrderReference(
    int Id,
    string DriverCode,
    string FullName,
    bool IsCurrentlyEligible);
