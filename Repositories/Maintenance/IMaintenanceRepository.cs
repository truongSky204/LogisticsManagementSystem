using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Maintenance;

public interface IMaintenanceRepository
{
    Task<IMaintenanceRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<MaintenanceRecord>> GetPagedAsync(
        MaintenanceQuery query,
        CancellationToken cancellationToken = default);

    Task<MaintenanceRecord?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaintenanceVehicleReference>> GetVehicleReferencesAsync(
        CancellationToken cancellationToken = default);

    Task<Vehicle?> GetVehicleByIdAsync(
        int vehicleId,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveTripAsync(
        int vehicleId,
        CancellationToken cancellationToken = default);

    Task<bool> HasOtherInProgressRecordAsync(
        int vehicleId,
        int? excludedRecordId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        MaintenanceRecord record,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IMaintenanceRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class MaintenanceQuery
{
    public string? SearchTerm { get; init; }
    public int? VehicleId { get; init; }
    public MaintenanceStatus? Status { get; init; }
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public string SortBy { get; init; } = "maintenanceDate";
    public bool SortDescending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record MaintenanceVehicleReference(
    int Id,
    string VehicleCode,
    string LicensePlate,
    VehicleStatus Status);
