namespace TransportLogisticsManagement.ViewModels.Dashboard;

public sealed class DashboardViewModel
{
    public DateTime LastUpdated { get; init; }
    public int TotalVehicles { get; init; }
    public int ActiveVehicles { get; init; }
    public int VehiclesInMaintenance { get; init; }
    public int TotalDrivers { get; init; }
    public int TotalCustomers { get; init; }
    public int TotalTransportOrders { get; init; }
    public int OrdersInTransit { get; init; }
    public int CompletedOrders { get; init; }
    public decimal MonthlyRevenue { get; init; }
    public decimal MonthlyOperatingCost { get; init; }
    public IReadOnlyList<ChartDataPointViewModel> MonthlyRevenueData { get; init; } = [];
    public IReadOnlyList<ChartDataPointViewModel> OrderStatusData { get; init; } = [];
    public IReadOnlyList<ChartDataPointViewModel> OperatingCostData { get; init; } = [];
    public IReadOnlyList<ChartDataPointViewModel> VehicleUtilizationData { get; init; } = [];
    public IReadOnlyList<ChartDataPointViewModel> TopRouteData { get; init; } = [];
    public IReadOnlyList<RecentOrderViewModel> RecentOrders { get; init; } = [];
    public IReadOnlyList<DashboardAlertViewModel> MaintenanceAlerts { get; init; } = [];
    public IReadOnlyList<DashboardAlertViewModel> LicenseAlerts { get; init; } = [];
    public IReadOnlyList<DashboardAlertViewModel> LateDeliveryAlerts { get; init; } = [];
    public decimal SixMonthRevenueInMillions => MonthlyRevenueData.Sum(item => item.Value);
    public int CurrentMonthOrderCount => (int)OrderStatusData.Sum(item => item.Value);
    public decimal VehicleUtilizationRate => VehicleUtilizationData.FirstOrDefault()?.Value ?? 0;
    public int TotalAlertCount => MaintenanceAlerts.Count + LicenseAlerts.Count + LateDeliveryAlerts.Count;
}

public sealed class ChartDataPointViewModel
{
    public required string Label { get; init; }
    public decimal Value { get; init; }
}

public sealed class RecentOrderViewModel
{
    public required string OrderCode { get; init; }
    public required string CustomerName { get; init; }
    public required string Route { get; init; }
    public required string CreatedAt { get; init; }
    public required string Status { get; init; }
    public required string StatusCssClass { get; init; }
}

public sealed class DashboardAlertViewModel
{
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string DueText { get; init; }
    public required string SeverityCssClass { get; init; }
}
