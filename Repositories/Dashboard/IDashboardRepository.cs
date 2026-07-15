using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.Repositories.Dashboard;

public interface IDashboardRepository
{
    Task<DashboardDataSnapshot> GetSnapshotAsync(
        DashboardQueryPeriod period,
        CancellationToken cancellationToken = default);
}

public sealed record DashboardQueryPeriod(
    DateTime Today,
    DateTime CurrentMonthStart,
    DateTime NextMonthStart,
    DateTime PreviousMonthStart,
    DateTime SixMonthStart,
    DateTimeOffset CurrentMonthStartUtc,
    DateTimeOffset NextMonthStartUtc,
    DateTimeOffset PreviousMonthStartUtc,
    DateTimeOffset SixMonthStartUtc,
    DateTimeOffset CurrentYearStartUtc);

public sealed class DashboardDataSnapshot
{
    public IReadOnlyList<DashboardVehicleStatusCount> VehicleStatusCounts { get; init; } = [];
    public int NewVehiclesThisMonth { get; init; }
    public int TotalDrivers { get; init; }
    public int WorkingDrivers { get; init; }
    public int TotalCustomers { get; init; }
    public int NewCustomersThisMonth { get; init; }
    public IReadOnlyList<DashboardOrderStatusCount> OrderStatusCounts { get; init; } = [];
    public IReadOnlyList<DashboardOrderStatusCount> CurrentMonthOrderStatusCounts { get; init; } = [];
    public int OrdersCreatedThisYear { get; init; }
    public int LateOrderCount { get; init; }
    public IReadOnlyList<DashboardPaymentRecord> RevenuePayments { get; init; } = [];
    public IReadOnlyList<DashboardExpenseRecord> Expenses { get; init; } = [];
    public IReadOnlyList<DashboardFuelRecord> FuelTransactions { get; init; } = [];
    public IReadOnlyList<DashboardMaintenanceCostRecord> MaintenanceCosts { get; init; } = [];
    public IReadOnlyList<DashboardRouteTripRecord> RouteTrips { get; init; } = [];
    public IReadOnlyList<DashboardRecentOrderRecord> RecentOrders { get; init; } = [];
    public int UpcomingMaintenanceCount { get; init; }
    public IReadOnlyList<DashboardMaintenanceAlertRecord> MaintenanceAlerts { get; init; } = [];
    public IReadOnlyList<DashboardLicenseAlertRecord> LicenseAlerts { get; init; } = [];
    public IReadOnlyList<DashboardLateOrderRecord> LateOrders { get; init; } = [];
}

public sealed record DashboardVehicleStatusCount(VehicleStatus Status, int Count);

public sealed record DashboardOrderStatusCount(TransportOrderStatus Status, int Count);

public sealed record DashboardPaymentRecord(
    DateTime PaymentDate,
    decimal Amount,
    PaymentStatus Status);

public sealed record DashboardExpenseRecord(
    ExpenseType ExpenseType,
    decimal Amount,
    DateTimeOffset RecordedAt);

public sealed record DashboardFuelRecord(decimal Amount, DateTimeOffset RecordedAt);

public sealed record DashboardMaintenanceCostRecord(
    decimal Amount,
    DateTime MaintenanceDate);

public sealed record DashboardRouteTripRecord(
    int RouteId,
    string Origin,
    string Destination);

public sealed record DashboardRecentOrderRecord(
    int Id,
    string OrderCode,
    string CustomerName,
    string PickupLocation,
    string DeliveryLocation,
    DateTimeOffset CreatedAt,
    TransportOrderStatus Status);

public sealed record DashboardMaintenanceAlertRecord(
    string LicensePlate,
    string MaintenanceType,
    DateTime MaintenanceDate);

public sealed record DashboardLicenseAlertRecord(
    string DriverCode,
    string FullName,
    string LicenseClass,
    DateTime LicenseExpiryDate);

public sealed record DashboardLateOrderRecord(
    string OrderCode,
    string PickupLocation,
    string DeliveryLocation,
    DateTime ExpectedDeliveryDate);
