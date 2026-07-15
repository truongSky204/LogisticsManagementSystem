using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.TransportOrders;

public sealed class TransportOrderRepository(ApplicationDbContext dbContext)
    : ITransportOrderRepository
{
    public async Task<ITransportOrderRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new TransportOrderRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<TransportOrder>> GetPagedAsync(
        TransportOrderQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TransportOrder> orders = dbContext.TransportOrders
            .AsNoTracking()
            .Include(order => order.Customer)
            .Include(order => order.Vehicle)
            .Include(order => order.Driver);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            orders = orders.Where(order =>
                order.OrderCode.Contains(searchTerm) ||
                order.Customer.Name.Contains(searchTerm));
        }

        if (query.Status.HasValue)
        {
            orders = orders.Where(order => order.Status == query.Status.Value);
        }

        if (query.PaymentStatus.HasValue)
        {
            orders = orders.Where(order =>
                order.PaymentStatus == query.PaymentStatus.Value);
        }

        if (query.CreatedFrom.HasValue)
        {
            orders = orders.Where(order =>
                order.CreatedAt >= query.CreatedFrom.Value);
        }

        if (query.CreatedToExclusive.HasValue)
        {
            orders = orders.Where(order =>
                order.CreatedAt < query.CreatedToExclusive.Value);
        }

        var totalItems = await orders.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        orders = ApplySorting(orders, query.SortBy, query.SortDescending);

        var items = await orders
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TransportOrder>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<TransportOrder?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TransportOrder> query = dbContext.TransportOrders
            .Include(order => order.Customer)
            .Include(order => order.Vehicle)
            .Include(order => order.Driver);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            order => order.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<CustomerOrderReference>> GetCustomerReferencesAsync(
        int? retainedCustomerId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Customers
            .AsNoTracking()
            .Where(customer =>
                customer.Status == CustomerStatus.Active ||
                (retainedCustomerId.HasValue &&
                 customer.Id == retainedCustomerId.Value))
            .OrderBy(customer => customer.Name)
            .ThenBy(customer => customer.CustomerCode)
            .Select(customer => new CustomerOrderReference(
                customer.Id,
                customer.CustomerCode,
                customer.Name,
                customer.Status == CustomerStatus.Active))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<VehicleOrderReference>> GetVehicleReferencesAsync(
        int? retainedVehicleId,
        DateTime today,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Vehicles
            .AsNoTracking()
            .Where(vehicle =>
                (vehicle.Status == VehicleStatus.Available &&
                 vehicle.RegistrationExpiryDate >= today) ||
                (retainedVehicleId.HasValue &&
                 vehicle.Id == retainedVehicleId.Value))
            .OrderBy(vehicle => vehicle.VehicleCode)
            .ThenBy(vehicle => vehicle.LicensePlate)
            .Select(vehicle => new VehicleOrderReference(
                vehicle.Id,
                vehicle.VehicleCode,
                vehicle.LicensePlate,
                vehicle.Status == VehicleStatus.Available &&
                vehicle.RegistrationExpiryDate >= today))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DriverOrderReference>> GetDriverReferencesAsync(
        int? retainedDriverId,
        DateTime today,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Drivers
            .AsNoTracking()
            .Where(driver =>
                (driver.Status == DriverStatus.Available &&
                 driver.LicenseExpiryDate >= today) ||
                (retainedDriverId.HasValue &&
                 driver.Id == retainedDriverId.Value))
            .OrderBy(driver => driver.FullName)
            .ThenBy(driver => driver.DriverCode)
            .Select(driver => new DriverOrderReference(
                driver.Id,
                driver.DriverCode,
                driver.FullName,
                driver.Status == DriverStatus.Available &&
                driver.LicenseExpiryDate >= today))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> CustomerCanBeAssignedAsync(
        int customerId,
        int? retainedCustomerId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Customers
            .AsNoTracking()
            .AnyAsync(
                customer =>
                    customer.Id == customerId &&
                    (customer.Status == CustomerStatus.Active ||
                     (retainedCustomerId.HasValue &&
                      customer.Id == retainedCustomerId.Value)),
                cancellationToken);
    }

    public Task<bool> VehicleCanBeAssignedAsync(
        int vehicleId,
        int? retainedVehicleId,
        DateTime today,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Vehicles
            .AsNoTracking()
            .AnyAsync(
                vehicle =>
                    vehicle.Id == vehicleId &&
                    ((vehicle.Status == VehicleStatus.Available &&
                      vehicle.RegistrationExpiryDate >= today) ||
                     (retainedVehicleId.HasValue &&
                      vehicle.Id == retainedVehicleId.Value)),
                cancellationToken);
    }

    public Task<bool> DriverCanBeAssignedAsync(
        int driverId,
        int? retainedDriverId,
        DateTime today,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Drivers
            .AsNoTracking()
            .AnyAsync(
                driver =>
                    driver.Id == driverId &&
                    ((driver.Status == DriverStatus.Available &&
                      driver.LicenseExpiryDate >= today) ||
                     (retainedDriverId.HasValue &&
                      driver.Id == retainedDriverId.Value)),
                cancellationToken);
    }

    public Task<bool> OrderCodeExistsAsync(
        string orderCode,
        int? excludedOrderId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.TransportOrders
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                order =>
                    order.OrderCode == orderCode &&
                    (!excludedOrderId.HasValue ||
                     order.Id != excludedOrderId.Value),
                cancellationToken);
    }

    public Task AddAsync(
        TransportOrder order,
        CancellationToken cancellationToken = default)
    {
        return dbContext.TransportOrders
            .AddAsync(order, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<TransportOrder> ApplySorting(
        IQueryable<TransportOrder> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<TransportOrder> sortedQuery = (sortBy, descending) switch
        {
            ("orderCode", false) => query.OrderBy(order => order.OrderCode),
            ("orderCode", true) => query.OrderByDescending(order => order.OrderCode),
            ("customer", false) => query.OrderBy(order => order.Customer.Name),
            ("customer", true) => query.OrderByDescending(order => order.Customer.Name),
            ("pickupLocation", false) => query.OrderBy(order => order.PickupLocation),
            ("pickupLocation", true) => query.OrderByDescending(order => order.PickupLocation),
            ("deliveryLocation", false) => query.OrderBy(order => order.DeliveryLocation),
            ("deliveryLocation", true) => query.OrderByDescending(order => order.DeliveryLocation),
            ("vehicle", false) => query.OrderBy(order => order.Vehicle.LicensePlate),
            ("vehicle", true) => query.OrderByDescending(order => order.Vehicle.LicensePlate),
            ("driver", false) => query.OrderBy(order => order.Driver.FullName),
            ("driver", true) => query.OrderByDescending(order => order.Driver.FullName),
            ("status", false) => query.OrderBy(order => order.Status),
            ("status", true) => query.OrderByDescending(order => order.Status),
            ("paymentStatus", false) => query.OrderBy(order => order.PaymentStatus),
            ("paymentStatus", true) => query.OrderByDescending(order => order.PaymentStatus),
            ("expectedDeliveryDate", false) => query.OrderBy(order => order.ExpectedDeliveryDate),
            ("expectedDeliveryDate", true) => query.OrderByDescending(order => order.ExpectedDeliveryDate),
            ("createdAt", false) => query.OrderBy(order => order.CreatedAt),
            _ => query.OrderByDescending(order => order.CreatedAt)
        };

        return sortedQuery.ThenByDescending(order => order.Id);
    }

    private sealed class TransportOrderRepositoryTransaction(
        IDbContextTransaction transaction) : ITransportOrderRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
