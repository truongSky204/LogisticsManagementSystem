namespace TransportLogisticsManagement.ViewModels.Reports;

public sealed class ReportViewModel
{
    public DateTime DateFrom { get; init; }
    public DateTime DateTo { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
    public string? DateRangeError { get; init; }
    public decimal TotalRevenue { get; init; }
    public decimal TotalOperatingCost { get; init; }
    public decimal NetResult => TotalRevenue - TotalOperatingCost;
    public int CompletedTripCount { get; init; }
    public int PerformingDriverCount { get; init; }
    public int OutstandingOrderCount { get; init; }
    public IReadOnlyList<ReportFinancialPointViewModel> FinancialTrend { get; init; } = [];
    public IReadOnlyList<ReportChartPointViewModel> ExpenseBreakdown { get; init; } = [];
    public IReadOnlyList<ReportPerformanceItemViewModel> VehiclePerformance { get; init; } = [];
    public IReadOnlyList<ReportPerformanceItemViewModel> DriverPerformance { get; init; } = [];
    public IReadOnlyList<ReportChartPointViewModel> PaymentStatusBreakdown { get; init; } = [];
    public IReadOnlyList<ReportDebtItemViewModel> CustomerDebts { get; init; } = [];
    public bool HasData => FinancialTrend.Any(point => point.Revenue > 0 || point.Cost > 0) ||
                           VehiclePerformance.Count > 0 ||
                           DriverPerformance.Count > 0 ||
                           PaymentStatusBreakdown.Any(point => point.Value > 0);
}

public sealed class ReportFinancialPointViewModel
{
    public required string Label { get; init; }
    public decimal Revenue { get; init; }
    public decimal Cost { get; init; }
}

public sealed class ReportChartPointViewModel
{
    public required string Label { get; init; }
    public decimal Value { get; init; }
}

public sealed class ReportPerformanceItemViewModel
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public int TripCount { get; init; }
    public int CompletedTripCount { get; init; }
    public decimal CompletionRate { get; init; }
    public decimal DistanceKilometers { get; init; }
}

public sealed class ReportDebtItemViewModel
{
    public required string CustomerCode { get; init; }
    public required string CustomerName { get; init; }
    public int UnpaidOrderCount { get; init; }
    public int PartiallyPaidOrderCount { get; init; }
    public decimal RecordedPaymentAmount { get; init; }
    public int OutstandingOrderCount => UnpaidOrderCount + PartiallyPaidOrderCount;
}
