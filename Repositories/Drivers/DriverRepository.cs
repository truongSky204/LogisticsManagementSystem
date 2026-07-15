using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Drivers;

public sealed class DriverRepository(ApplicationDbContext dbContext) : IDriverRepository
{
    public async Task<IDriverRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new DriverRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<Driver>> GetPagedAsync(
        DriverQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Driver> drivers = dbContext.Set<Driver>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            var normalizedPhoneSearchTerm = query.NormalizedPhoneSearchTerm;

            drivers = drivers.Where(driver =>
                driver.FullName.Contains(searchTerm) ||
                driver.DriverCode.Contains(searchTerm) ||
                driver.PhoneNumber.Contains(searchTerm) ||
                (!string.IsNullOrEmpty(normalizedPhoneSearchTerm) &&
                 driver.PhoneNumber.Contains(normalizedPhoneSearchTerm)));
        }

        if (query.Status.HasValue)
        {
            drivers = drivers.Where(driver => driver.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.LicenseClass))
        {
            drivers = drivers.Where(driver => driver.LicenseClass == query.LicenseClass);
        }

        var totalItems = await drivers.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        drivers = ApplySorting(drivers, query.SortBy, query.SortDescending);

        var items = await drivers
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Driver>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<Driver?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Driver> query = dbContext.Set<Driver>();

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            driver => driver.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetLicenseClassesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<Driver>()
            .AsNoTracking()
            .Select(driver => driver.LicenseClass)
            .Distinct()
            .OrderBy(licenseClass => licenseClass)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> DriverCodeExistsAsync(
        string driverCode,
        int? excludedDriverId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<Driver>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                driver =>
                    driver.DriverCode == driverCode &&
                    (!excludedDriverId.HasValue || driver.Id != excludedDriverId.Value),
                cancellationToken);
    }

    public Task<bool> DrivingLicenseExistsAsync(
        string normalizedDrivingLicenseNumber,
        int? excludedDriverId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<Driver>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                driver =>
                    driver.NormalizedDrivingLicenseNumber ==
                    normalizedDrivingLicenseNumber &&
                    (!excludedDriverId.HasValue || driver.Id != excludedDriverId.Value),
                cancellationToken);
    }

    public Task AddAsync(
        Driver driver,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<Driver>().AddAsync(driver, cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Driver> ApplySorting(
        IQueryable<Driver> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<Driver> sortedQuery = (sortBy, descending) switch
        {
            ("fullName", false) => query.OrderBy(driver => driver.FullName),
            ("fullName", true) => query.OrderByDescending(driver => driver.FullName),
            ("phoneNumber", false) => query.OrderBy(driver => driver.PhoneNumber),
            ("phoneNumber", true) => query.OrderByDescending(driver => driver.PhoneNumber),
            ("email", false) => query.OrderBy(driver => driver.Email),
            ("email", true) => query.OrderByDescending(driver => driver.Email),
            ("drivingLicenseNumber", false) =>
                query.OrderBy(driver => driver.DrivingLicenseNumber),
            ("drivingLicenseNumber", true) =>
                query.OrderByDescending(driver => driver.DrivingLicenseNumber),
            ("licenseClass", false) => query.OrderBy(driver => driver.LicenseClass),
            ("licenseClass", true) => query.OrderByDescending(driver => driver.LicenseClass),
            ("licenseExpiryDate", false) =>
                query.OrderBy(driver => driver.LicenseExpiryDate),
            ("licenseExpiryDate", true) =>
                query.OrderByDescending(driver => driver.LicenseExpiryDate),
            ("status", false) => query.OrderBy(driver => driver.Status),
            ("status", true) => query.OrderByDescending(driver => driver.Status),
            ("driverCode", true) => query.OrderByDescending(driver => driver.DriverCode),
            _ => query.OrderBy(driver => driver.DriverCode)
        };

        return sortedQuery.ThenBy(driver => driver.Id);
    }

    private sealed class DriverRepositoryTransaction(IDbContextTransaction transaction)
        : IDriverRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
