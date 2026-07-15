using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.Repositories.Reports;

public interface IReportRepository
{
    Task<ReportDataSnapshot> GetSnapshotAsync(
        DateTime dateFrom,
        DateTime dateTo,
        DateTimeOffset utcFrom,
        DateTimeOffset utcToExclusive,
        CancellationToken cancellationToken = default);
}

public sealed class ReportDataSnapshot
{
    public IReadOnlyList<ReportPaymentRecord> Payments { get; init; } = [];
    public IReadOnlyList<ReportExpenseRecord> Expenses { get; init; } = [];
    public IReadOnlyList<ReportFuelRecord> FuelTransactions { get; init; } = [];
    public IReadOnlyList<ReportMaintenanceRecord> MaintenanceRecords { get; init; } = [];
    public IReadOnlyList<ReportTripRecord> Trips { get; init; } = [];
    public IReadOnlyList<ReportOrderRecord> Orders { get; init; } = [];
}

public sealed record ReportPaymentRecord(
    int TransportOrderId,
    int CustomerId,
    string CustomerCode,
    string CustomerName,
    decimal Amount,
    DateTime PaymentDate,
    PaymentStatus Status);

public sealed record ReportExpenseRecord(
    decimal Amount,
    DateTimeOffset RecordedAt);

public sealed record ReportFuelRecord(
    decimal Amount,
    DateTimeOffset RecordedAt);

public sealed record ReportMaintenanceRecord(
    decimal Amount,
    DateTime MaintenanceDate);

public sealed record ReportTripRecord(
    int VehicleId,
    string VehicleCode,
    string LicensePlate,
    int DriverId,
    string DriverCode,
    string DriverName,
    decimal DistanceKilometers,
    TripStatus Status,
    DateTimeOffset ActivityDate);

public sealed record ReportOrderRecord(
    int TransportOrderId,
    string OrderCode,
    int CustomerId,
    string CustomerCode,
    string CustomerName,
    TransportOrderStatus Status,
    PaymentStatus PaymentStatus,
    DateTimeOffset CreatedAt);
