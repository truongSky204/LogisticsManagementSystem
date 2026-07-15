using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Drivers;

public interface IDriverRepository
{
    Task<IDriverRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<Driver>> GetPagedAsync(
        DriverQuery query,
        CancellationToken cancellationToken = default);

    Task<Driver?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetLicenseClassesAsync(
        CancellationToken cancellationToken = default);

    Task<bool> DriverCodeExistsAsync(
        string driverCode,
        int? excludedDriverId = null,
        CancellationToken cancellationToken = default);

    Task<bool> DrivingLicenseExistsAsync(
        string normalizedDrivingLicenseNumber,
        int? excludedDriverId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Driver driver, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IDriverRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class DriverQuery
{
    public string? SearchTerm { get; init; }
    public string? NormalizedPhoneSearchTerm { get; init; }
    public DriverStatus? Status { get; init; }
    public string? LicenseClass { get; init; }
    public string SortBy { get; init; } = "driverCode";
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
