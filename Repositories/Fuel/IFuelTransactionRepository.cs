using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Fuel;

public interface IFuelTransactionRepository
{
    Task<IFuelRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<FuelTransaction>> GetPagedAsync(
        FuelTransactionQuery query,
        CancellationToken cancellationToken = default);

    Task<FuelTransaction?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FuelReference>> GetVehicleReferencesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FuelReference>> GetDriverReferencesAsync(
        CancellationToken cancellationToken = default);

    Task<bool> VehicleExistsAsync(
        int vehicleId,
        CancellationToken cancellationToken = default);

    Task<bool> DriverExistsAsync(
        int driverId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        FuelTransaction transaction,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IFuelRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class FuelTransactionQuery
{
    public string? SearchTerm { get; init; }
    public int? VehicleId { get; init; }
    public int? DriverId { get; init; }
    public DateTimeOffset? CreatedFrom { get; init; }
    public DateTimeOffset? CreatedToExclusive { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public bool SortDescending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record FuelReference(int Id, string DisplayName);
