using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Data;

namespace TransportLogisticsManagement.Repositories.Reports;

public sealed class ReportRepository(ApplicationDbContext dbContext) : IReportRepository
{
    public async Task<ReportDataSnapshot> GetSnapshotAsync(
        DateTime dateFrom,
        DateTime dateTo,
        DateTimeOffset utcFrom,
        DateTimeOffset utcToExclusive,
        CancellationToken cancellationToken = default)
    {
        var payments = await dbContext.Payments
            .AsNoTracking()
            .Where(payment =>
                payment.PaymentDate >= dateFrom &&
                payment.PaymentDate <= dateTo)
            .Select(payment => new ReportPaymentRecord(
                payment.TransportOrderId,
                payment.CustomerId,
                payment.Customer.CustomerCode,
                payment.Customer.Name,
                payment.Amount,
                payment.PaymentDate,
                payment.Status))
            .ToListAsync(cancellationToken);

        var expenses = await dbContext.Expenses
            .AsNoTracking()
            .Where(expense =>
                expense.CreatedAt >= utcFrom &&
                expense.CreatedAt < utcToExclusive)
            .Select(expense => new ReportExpenseRecord(
                expense.Amount,
                expense.CreatedAt))
            .ToListAsync(cancellationToken);

        var fuelTransactions = await dbContext.FuelTransactions
            .AsNoTracking()
            .Where(transaction =>
                transaction.CreatedAt >= utcFrom &&
                transaction.CreatedAt < utcToExclusive)
            .Select(transaction => new ReportFuelRecord(
                transaction.TotalAmount,
                transaction.CreatedAt))
            .ToListAsync(cancellationToken);

        var maintenanceRecords = await dbContext.MaintenanceRecords
            .AsNoTracking()
            .Where(record =>
                record.MaintenanceDate >= dateFrom &&
                record.MaintenanceDate <= dateTo)
            .Select(record => new ReportMaintenanceRecord(
                record.Cost,
                record.MaintenanceDate))
            .ToListAsync(cancellationToken);

        var trips = await dbContext.Trips
            .AsNoTracking()
            .Where(trip =>
                (trip.StartedAt ?? trip.CreatedAt) >= utcFrom &&
                (trip.StartedAt ?? trip.CreatedAt) < utcToExclusive)
            .Select(trip => new ReportTripRecord(
                trip.VehicleId,
                trip.Vehicle.VehicleCode,
                trip.Vehicle.LicensePlate,
                trip.DriverId,
                trip.Driver.DriverCode,
                trip.Driver.FullName,
                trip.TransportRoute.DistanceKilometers,
                trip.Status,
                trip.StartedAt ?? trip.CreatedAt))
            .ToListAsync(cancellationToken);

        var orders = await dbContext.TransportOrders
            .AsNoTracking()
            .Where(order =>
                order.CreatedAt >= utcFrom &&
                order.CreatedAt < utcToExclusive)
            .Select(order => new ReportOrderRecord(
                order.Id,
                order.OrderCode,
                order.CustomerId,
                order.Customer.CustomerCode,
                order.Customer.Name,
                order.Status,
                order.PaymentStatus,
                order.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ReportDataSnapshot
        {
            Payments = payments,
            Expenses = expenses,
            FuelTransactions = fuelTransactions,
            MaintenanceRecords = maintenanceRecords,
            Trips = trips,
            Orders = orders
        };
    }
}
