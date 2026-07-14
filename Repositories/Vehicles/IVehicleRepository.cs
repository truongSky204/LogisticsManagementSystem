using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Vehicles;

public interface IVehicleRepository
{
    Task<PagedResult<Vehicle>> GetPagedAsync(
        VehicleQuery query,
        CancellationToken cancellationToken = default);

    Task<Vehicle?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VehicleType>> GetVehicleTypesAsync(
        CancellationToken cancellationToken = default);

    Task<bool> VehicleTypeExistsAsync(
        int vehicleTypeId,
        CancellationToken cancellationToken = default);

    Task<bool> LicensePlateExistsAsync(
        string normalizedLicensePlate,
        int? excludedVehicleId = null,
        CancellationToken cancellationToken = default);

    Task<bool> VehicleCodeExistsAsync(
        string vehicleCode,
        int? excludedVehicleId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed class VehicleQuery
{
    public string? SearchTerm { get; init; }
    public string? NormalizedSearchTerm { get; init; }
    public int? VehicleTypeId { get; init; }
    public VehicleStatus? Status { get; init; }
    public string SortBy { get; init; } = "vehicleCode";
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
