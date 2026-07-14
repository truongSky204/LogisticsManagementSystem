using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Vehicles;

public sealed class VehicleRepository(ApplicationDbContext dbContext) : IVehicleRepository
{
    public async Task<PagedResult<Vehicle>> GetPagedAsync(
        VehicleQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Vehicle> vehicles = dbContext.Vehicles
            .AsNoTracking()
            .Include(vehicle => vehicle.VehicleType);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();

            if (!string.IsNullOrEmpty(query.NormalizedSearchTerm))
            {
                var normalizedSearchTerm = query.NormalizedSearchTerm;
                vehicles = vehicles.Where(vehicle =>
                    vehicle.VehicleCode.Contains(searchTerm) ||
                    vehicle.LicensePlate.Contains(searchTerm) ||
                    vehicle.NormalizedLicensePlate.Contains(normalizedSearchTerm));
            }
            else
            {
                vehicles = vehicles.Where(vehicle =>
                    vehicle.VehicleCode.Contains(searchTerm) ||
                    vehicle.LicensePlate.Contains(searchTerm));
            }
        }

        if (query.VehicleTypeId.HasValue)
        {
            vehicles = vehicles.Where(vehicle =>
                vehicle.VehicleTypeId == query.VehicleTypeId.Value);
        }

        if (query.Status.HasValue)
        {
            vehicles = vehicles.Where(vehicle => vehicle.Status == query.Status.Value);
        }

        var totalItems = await vehicles.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        vehicles = ApplySorting(vehicles, query.SortBy, query.SortDescending);

        var items = await vehicles
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Vehicle>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<Vehicle?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Vehicle> query = dbContext.Vehicles
            .Include(vehicle => vehicle.VehicleType);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            vehicle => vehicle.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<VehicleType>> GetVehicleTypesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.VehicleTypes
            .AsNoTracking()
            .OrderBy(vehicleType => vehicleType.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> VehicleTypeExistsAsync(
        int vehicleTypeId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.VehicleTypes
            .AsNoTracking()
            .AnyAsync(vehicleType => vehicleType.Id == vehicleTypeId, cancellationToken);
    }

    public Task<bool> LicensePlateExistsAsync(
        string normalizedLicensePlate,
        int? excludedVehicleId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Vehicles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                vehicle =>
                    vehicle.NormalizedLicensePlate == normalizedLicensePlate &&
                    (!excludedVehicleId.HasValue || vehicle.Id != excludedVehicleId.Value),
                cancellationToken);
    }

    public Task<bool> VehicleCodeExistsAsync(
        string vehicleCode,
        int? excludedVehicleId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Vehicles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                vehicle =>
                    vehicle.VehicleCode == vehicleCode &&
                    (!excludedVehicleId.HasValue || vehicle.Id != excludedVehicleId.Value),
                cancellationToken);
    }

    public Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken = default)
    {
        return dbContext.Vehicles.AddAsync(vehicle, cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Vehicle> ApplySorting(
        IQueryable<Vehicle> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<Vehicle> sortedQuery = (sortBy, descending) switch
        {
            ("licensePlate", false) => query.OrderBy(vehicle => vehicle.LicensePlate),
            ("licensePlate", true) => query.OrderByDescending(vehicle => vehicle.LicensePlate),
            ("vehicleType", false) => query.OrderBy(vehicle => vehicle.VehicleType.Name),
            ("vehicleType", true) => query.OrderByDescending(vehicle => vehicle.VehicleType.Name),
            ("brand", false) => query.OrderBy(vehicle => vehicle.Brand),
            ("brand", true) => query.OrderByDescending(vehicle => vehicle.Brand),
            ("manufactureYear", false) => query.OrderBy(vehicle => vehicle.ManufactureYear),
            ("manufactureYear", true) => query.OrderByDescending(vehicle => vehicle.ManufactureYear),
            ("loadCapacity", false) => query.OrderBy(vehicle => vehicle.LoadCapacity),
            ("loadCapacity", true) => query.OrderByDescending(vehicle => vehicle.LoadCapacity),
            ("registrationDate", false) => query.OrderBy(vehicle => vehicle.RegistrationDate),
            ("registrationDate", true) => query.OrderByDescending(vehicle => vehicle.RegistrationDate),
            ("registrationExpiryDate", false) => query.OrderBy(vehicle => vehicle.RegistrationExpiryDate),
            ("registrationExpiryDate", true) => query.OrderByDescending(vehicle => vehicle.RegistrationExpiryDate),
            ("status", false) => query.OrderBy(vehicle => vehicle.Status),
            ("status", true) => query.OrderByDescending(vehicle => vehicle.Status),
            ("vehicleCode", true) => query.OrderByDescending(vehicle => vehicle.VehicleCode),
            _ => query.OrderBy(vehicle => vehicle.VehicleCode)
        };

        return sortedQuery.ThenBy(vehicle => vehicle.Id);
    }
}
