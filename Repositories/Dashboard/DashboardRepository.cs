using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.Repositories.Dashboard;

public sealed class DashboardRepository(ApplicationDbContext dbContext)
    : IDashboardRepository
{
    public async Task<DashboardDataSnapshot> GetSnapshotAsync(
        DashboardQueryPeriod period,
        CancellationToken cancellationToken = default)
    {
        var vehicleStatusCounts = await dbContext.Vehicles
            .AsNoTracking()
            .GroupBy(vehicle => vehicle.Status)
            .Select(group => new DashboardVehicleStatusCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        var newVehiclesThisMonth = await dbContext.Vehicles
            .AsNoTracking()
            .CountAsync(vehicle =>
                vehicle.CreatedAt >= period.CurrentMonthStartUtc &&
                vehicle.CreatedAt < period.NextMonthStartUtc,
                cancellationToken);

        var totalDrivers = await dbContext.Drivers
            .AsNoTracking()
            .CountAsync(cancellationToken);
        var workingDrivers = await dbContext.Drivers
            .AsNoTracking()
            .CountAsync(
                driver => driver.Status != DriverStatus.Resigned,
                cancellationToken);

        var totalCustomers = await dbContext.Customers
            .AsNoTracking()
            .CountAsync(cancellationToken);
        var newCustomersThisMonth = await dbContext.Customers
            .AsNoTracking()
            .CountAsync(customer =>
                customer.CreatedAt >= period.CurrentMonthStartUtc &&
                customer.CreatedAt < period.NextMonthStartUtc,
                cancellationToken);

        var orderStatusCounts = await dbContext.TransportOrders
            .AsNoTracking()
            .GroupBy(order => order.Status)
            .Select(group => new DashboardOrderStatusCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        var currentMonthOrderStatusCounts = await dbContext.TransportOrders
            .AsNoTracking()
            .Where(order =>
                order.CreatedAt >= period.CurrentMonthStartUtc &&
                order.CreatedAt < period.NextMonthStartUtc)
            .GroupBy(order => order.Status)
            .Select(group => new DashboardOrderStatusCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        var ordersCreatedThisYear = await dbContext.TransportOrders
            .AsNoTracking()
            .CountAsync(order =>
                order.CreatedAt >= period.CurrentYearStartUtc &&
                order.CreatedAt < period.NextMonthStartUtc,
                cancellationToken);

        var lateOrdersQuery = dbContext.TransportOrders
            .AsNoTracking()
            .Where(order =>
                order.ExpectedDeliveryDate < period.Today &&
                order.Status != TransportOrderStatus.Delivered &&
                order.Status != TransportOrderStatus.Cancelled);
        var lateOrderCount = await lateOrdersQuery.CountAsync(cancellationToken);
        var lateOrders = await lateOrdersQuery
            .OrderBy(order => order.ExpectedDeliveryDate)
            .ThenBy(order => order.OrderCode)
            .Take(5)
            .Select(order => new DashboardLateOrderRecord(
                order.OrderCode,
                order.PickupLocation,
                order.DeliveryLocation,
                order.ExpectedDeliveryDate))
            .ToListAsync(cancellationToken);

        var revenuePayments = await dbContext.Payments
            .AsNoTracking()
            .Where(payment =>
                payment.PaymentDate >= period.SixMonthStart &&
                payment.PaymentDate < period.NextMonthStart &&
                payment.Status != PaymentStatus.Unpaid)
            .Select(payment => new DashboardPaymentRecord(
                payment.PaymentDate,
                payment.Amount,
                payment.Status))
            .ToListAsync(cancellationToken);

        var expenses = await dbContext.Expenses
            .AsNoTracking()
            .Where(expense =>
                expense.CreatedAt >= period.PreviousMonthStartUtc &&
                expense.CreatedAt < period.NextMonthStartUtc)
            .Select(expense => new DashboardExpenseRecord(
                expense.ExpenseType,
                expense.Amount,
                expense.CreatedAt))
            .ToListAsync(cancellationToken);
        var fuelTransactions = await dbContext.FuelTransactions
            .AsNoTracking()
            .Where(transaction =>
                transaction.CreatedAt >= period.PreviousMonthStartUtc &&
                transaction.CreatedAt < period.NextMonthStartUtc)
            .Select(transaction => new DashboardFuelRecord(
                transaction.TotalAmount,
                transaction.CreatedAt))
            .ToListAsync(cancellationToken);
        var maintenanceCosts = await dbContext.MaintenanceRecords
            .AsNoTracking()
            .Where(record =>
                record.Status != MaintenanceStatus.Cancelled &&
                record.MaintenanceDate >= period.PreviousMonthStart &&
                record.MaintenanceDate < period.NextMonthStart)
            .Select(record => new DashboardMaintenanceCostRecord(
                record.Cost,
                record.MaintenanceDate))
            .ToListAsync(cancellationToken);

        var routeTrips = await dbContext.Trips
            .AsNoTracking()
            .Where(trip =>
                trip.Status != TripStatus.Cancelled &&
                (trip.StartedAt ?? trip.CreatedAt) >= period.CurrentMonthStartUtc &&
                (trip.StartedAt ?? trip.CreatedAt) < period.NextMonthStartUtc)
            .Select(trip => new DashboardRouteTripRecord(
                trip.TransportRouteId,
                trip.TransportRoute.Origin,
                trip.TransportRoute.Destination))
            .ToListAsync(cancellationToken);

        var recentOrders = await dbContext.TransportOrders
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Take(5)
            .Select(order => new DashboardRecentOrderRecord(
                order.Id,
                order.OrderCode,
                order.Customer.Name,
                order.PickupLocation,
                order.DeliveryLocation,
                order.CreatedAt,
                order.Status))
            .ToListAsync(cancellationToken);

        var alertDateToExclusive = period.Today.AddDays(31);
        var maintenanceAlertsQuery = dbContext.MaintenanceRecords
            .AsNoTracking()
            .Where(record =>
                record.Status == MaintenanceStatus.Scheduled &&
                record.MaintenanceDate >= period.Today &&
                record.MaintenanceDate < alertDateToExclusive);
        var upcomingMaintenanceCount = await maintenanceAlertsQuery
            .CountAsync(cancellationToken);
        var maintenanceAlerts = await maintenanceAlertsQuery
            .OrderBy(record => record.MaintenanceDate)
            .ThenBy(record => record.Vehicle.LicensePlate)
            .Take(5)
            .Select(record => new DashboardMaintenanceAlertRecord(
                record.Vehicle.LicensePlate,
                record.MaintenanceType,
                record.MaintenanceDate))
            .ToListAsync(cancellationToken);

        var licenseAlerts = await dbContext.Drivers
            .AsNoTracking()
            .Where(driver =>
                driver.Status != DriverStatus.Resigned &&
                driver.LicenseExpiryDate >= period.Today &&
                driver.LicenseExpiryDate < alertDateToExclusive)
            .OrderBy(driver => driver.LicenseExpiryDate)
            .ThenBy(driver => driver.DriverCode)
            .Take(5)
            .Select(driver => new DashboardLicenseAlertRecord(
                driver.DriverCode,
                driver.FullName,
                driver.LicenseClass,
                driver.LicenseExpiryDate))
            .ToListAsync(cancellationToken);

        return new DashboardDataSnapshot
        {
            VehicleStatusCounts = vehicleStatusCounts,
            NewVehiclesThisMonth = newVehiclesThisMonth,
            TotalDrivers = totalDrivers,
            WorkingDrivers = workingDrivers,
            TotalCustomers = totalCustomers,
            NewCustomersThisMonth = newCustomersThisMonth,
            OrderStatusCounts = orderStatusCounts,
            CurrentMonthOrderStatusCounts = currentMonthOrderStatusCounts,
            OrdersCreatedThisYear = ordersCreatedThisYear,
            LateOrderCount = lateOrderCount,
            RevenuePayments = revenuePayments,
            Expenses = expenses,
            FuelTransactions = fuelTransactions,
            MaintenanceCosts = maintenanceCosts,
            RouteTrips = routeTrips,
            RecentOrders = recentOrders,
            UpcomingMaintenanceCount = upcomingMaintenanceCount,
            MaintenanceAlerts = maintenanceAlerts,
            LicenseAlerts = licenseAlerts,
            LateOrders = lateOrders
        };
    }
}
