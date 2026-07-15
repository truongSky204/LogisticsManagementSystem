using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Dashboard;
using TransportLogisticsManagement.ViewModels.Dashboard;

namespace TransportLogisticsManagement.Services.Dashboard;

public sealed class DatabaseDashboardService(
    IDashboardRepository dashboardRepository) : IDashboardService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<DashboardViewModel> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow.ToOffset(VietnamOffset);
        var today = now.Date;
        var currentMonthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonthStart = currentMonthStart.AddMonths(1);
        var previousMonthStart = currentMonthStart.AddMonths(-1);
        var sixMonthStart = currentMonthStart.AddMonths(-5);
        var currentYearStart = new DateTime(today.Year, 1, 1);
        var period = new DashboardQueryPeriod(
            today,
            currentMonthStart,
            nextMonthStart,
            previousMonthStart,
            sixMonthStart,
            ToUtcStartOfDay(currentMonthStart),
            ToUtcStartOfDay(nextMonthStart),
            ToUtcStartOfDay(previousMonthStart),
            ToUtcStartOfDay(sixMonthStart),
            ToUtcStartOfDay(currentYearStart));
        var snapshot = await dashboardRepository.GetSnapshotAsync(
            period,
            cancellationToken);

        var vehicleCounts = snapshot.VehicleStatusCounts.ToDictionary(
            item => item.Status,
            item => item.Count);
        var orderCounts = snapshot.OrderStatusCounts.ToDictionary(
            item => item.Status,
            item => item.Count);
        var currentMonthOrderCounts = snapshot.CurrentMonthOrderStatusCounts
            .ToDictionary(item => item.Status, item => item.Count);
        var totalVehicles = vehicleCounts.Values.Sum();
        var monthlyRevenue = SumRevenue(
            snapshot.RevenuePayments,
            currentMonthStart,
            nextMonthStart);
        var previousMonthRevenue = SumRevenue(
            snapshot.RevenuePayments,
            previousMonthStart,
            currentMonthStart);
        var monthlyOperatingCost = SumOperatingCost(
            snapshot,
            currentMonthStart,
            nextMonthStart);
        var previousMonthOperatingCost = SumOperatingCost(
            snapshot,
            previousMonthStart,
            currentMonthStart);

        return new DashboardViewModel
        {
            LastUpdated = now.DateTime,
            CurrentMonthDisplayName = $"Tháng {today.Month}/{today.Year}",
            TotalVehicles = totalVehicles,
            NewVehiclesThisMonth = snapshot.NewVehiclesThisMonth,
            ActiveVehicles = vehicleCounts.GetValueOrDefault(VehicleStatus.InTransit),
            VehiclesInMaintenance = vehicleCounts.GetValueOrDefault(
                VehicleStatus.Maintenance),
            UpcomingMaintenanceCount = snapshot.UpcomingMaintenanceCount,
            TotalDrivers = snapshot.TotalDrivers,
            WorkingDrivers = snapshot.WorkingDrivers,
            TotalCustomers = snapshot.TotalCustomers,
            NewCustomersThisMonth = snapshot.NewCustomersThisMonth,
            TotalTransportOrders = orderCounts.Values.Sum(),
            OrdersCreatedThisYear = snapshot.OrdersCreatedThisYear,
            OrdersInTransit = orderCounts.GetValueOrDefault(
                TransportOrderStatus.InTransit),
            ActiveRouteCountThisMonth = snapshot.RouteTrips
                .Select(trip => trip.RouteId)
                .Distinct()
                .Count(),
            LateOrderCount = snapshot.LateOrderCount,
            CompletedOrders = orderCounts.GetValueOrDefault(
                TransportOrderStatus.Delivered),
            CompletedOrdersThisMonth = currentMonthOrderCounts.GetValueOrDefault(
                TransportOrderStatus.Delivered),
            MonthlyRevenue = monthlyRevenue,
            MonthlyRevenueChangePercent = CalculateChangePercent(
                monthlyRevenue,
                previousMonthRevenue),
            MonthlyOperatingCost = monthlyOperatingCost,
            MonthlyOperatingCostChangePercent = CalculateChangePercent(
                monthlyOperatingCost,
                previousMonthOperatingCost),
            OperatingCostRevenueRatio = monthlyRevenue == 0
                ? 0
                : Math.Round(monthlyOperatingCost * 100m / monthlyRevenue, 1),
            MonthlyRevenueData = BuildRevenueTrend(
                snapshot.RevenuePayments,
                sixMonthStart,
                currentMonthStart),
            OrderStatusData = BuildOrderStatusData(currentMonthOrderCounts),
            OperatingCostData = BuildOperatingCostData(
                snapshot,
                currentMonthStart,
                nextMonthStart),
            VehicleUtilizationData = BuildVehicleUtilizationData(
                vehicleCounts,
                totalVehicles),
            TopRouteData = BuildTopRouteData(snapshot.RouteTrips),
            RecentOrders = snapshot.RecentOrders.Select(MapRecentOrder).ToList(),
            MaintenanceAlerts = snapshot.MaintenanceAlerts
                .Select(alert => MapMaintenanceAlert(alert, today))
                .ToList(),
            LicenseAlerts = snapshot.LicenseAlerts
                .Select(alert => MapLicenseAlert(alert, today))
                .ToList(),
            LateDeliveryAlerts = snapshot.LateOrders
                .Select(alert => MapLateOrder(alert, today))
                .ToList()
        };
    }

    private static decimal SumRevenue(
        IEnumerable<DashboardPaymentRecord> payments,
        DateTime dateFrom,
        DateTime dateToExclusive) =>
        payments
            .Where(payment =>
                payment.PaymentDate >= dateFrom &&
                payment.PaymentDate < dateToExclusive &&
                payment.Status != PaymentStatus.Unpaid)
            .Sum(payment => payment.Amount);

    private static decimal SumOperatingCost(
        DashboardDataSnapshot snapshot,
        DateTime dateFrom,
        DateTime dateToExclusive)
    {
        var expenseTotal = snapshot.Expenses
            .Where(expense => IsInDateRange(
                expense.RecordedAt,
                dateFrom,
                dateToExclusive))
            .Sum(expense => expense.Amount);
        var fuelTotal = snapshot.FuelTransactions
            .Where(transaction => IsInDateRange(
                transaction.RecordedAt,
                dateFrom,
                dateToExclusive))
            .Sum(transaction => transaction.Amount);
        var maintenanceTotal = snapshot.MaintenanceCosts
            .Where(record =>
                record.MaintenanceDate >= dateFrom &&
                record.MaintenanceDate < dateToExclusive)
            .Sum(record => record.Amount);
        return expenseTotal + fuelTotal + maintenanceTotal;
    }

    private static IReadOnlyList<ChartDataPointViewModel> BuildRevenueTrend(
        IReadOnlyCollection<DashboardPaymentRecord> payments,
        DateTime sixMonthStart,
        DateTime currentMonthStart)
    {
        var revenueByMonth = payments
            .Where(payment => payment.Status != PaymentStatus.Unpaid)
            .GroupBy(payment => payment.PaymentDate.Year * 100 + payment.PaymentDate.Month)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));
        var points = new List<ChartDataPointViewModel>(6);
        for (var month = sixMonthStart;
             month <= currentMonthStart;
             month = month.AddMonths(1))
        {
            var key = month.Year * 100 + month.Month;
            points.Add(new ChartDataPointViewModel
            {
                Label = $"Tháng {month.Month}",
                Value = Math.Round(
                    revenueByMonth.GetValueOrDefault(key) / 1_000_000m,
                    2)
            });
        }

        return points;
    }

    private static IReadOnlyList<ChartDataPointViewModel> BuildOrderStatusData(
        IReadOnlyDictionary<TransportOrderStatus, int> counts) =>
        Enum.GetValues<TransportOrderStatus>()
            .Select(status => new ChartDataPointViewModel
            {
                Label = GetOrderStatusDisplayName(status),
                Value = counts.GetValueOrDefault(status)
            })
            .ToList();

    private static IReadOnlyList<ChartDataPointViewModel> BuildOperatingCostData(
        DashboardDataSnapshot snapshot,
        DateTime currentMonthStart,
        DateTime nextMonthStart)
    {
        var expenses = snapshot.Expenses
            .Where(expense => IsInDateRange(
                expense.RecordedAt,
                currentMonthStart,
                nextMonthStart))
            .ToList();
        var fuel = expenses
                       .Where(expense => expense.ExpenseType == ExpenseType.Fuel)
                       .Sum(expense => expense.Amount) +
                   snapshot.FuelTransactions
                       .Where(transaction => IsInDateRange(
                           transaction.RecordedAt,
                           currentMonthStart,
                           nextMonthStart))
                       .Sum(transaction => transaction.Amount);
        var maintenance = expenses
                              .Where(expense =>
                                  expense.ExpenseType == ExpenseType.Maintenance)
                              .Sum(expense => expense.Amount) +
                          snapshot.MaintenanceCosts
                              .Where(record =>
                                  record.MaintenanceDate >= currentMonthStart &&
                                  record.MaintenanceDate < nextMonthStart)
                              .Sum(record => record.Amount);
        var toll = expenses
            .Where(expense => expense.ExpenseType == ExpenseType.Toll)
            .Sum(expense => expense.Amount);
        var other = expenses
            .Where(expense => expense.ExpenseType == ExpenseType.Other)
            .Sum(expense => expense.Amount);

        return
        [
            new() { Label = "Nhiên liệu", Value = ToMillions(fuel) },
            new() { Label = "Bảo trì", Value = ToMillions(maintenance) },
            new() { Label = "Cầu đường", Value = ToMillions(toll) },
            new() { Label = "Khác", Value = ToMillions(other) }
        ];
    }

    private static IReadOnlyList<ChartDataPointViewModel> BuildVehicleUtilizationData(
        IReadOnlyDictionary<VehicleStatus, int> counts,
        int totalVehicles)
    {
        decimal Percentage(int count) => totalVehicles == 0
            ? 0
            : Math.Round(count * 100m / totalVehicles, 1);

        return
        [
            new()
            {
                Label = "Đang hoạt động",
                Value = Percentage(counts.GetValueOrDefault(VehicleStatus.InTransit))
            },
            new()
            {
                Label = "Sẵn sàng",
                Value = Percentage(counts.GetValueOrDefault(VehicleStatus.Available))
            },
            new()
            {
                Label = "Bảo trì / sửa chữa",
                Value = Percentage(
                    counts.GetValueOrDefault(VehicleStatus.Maintenance) +
                    counts.GetValueOrDefault(VehicleStatus.Repairing))
            },
            new()
            {
                Label = "Ngừng hoạt động",
                Value = Percentage(counts.GetValueOrDefault(VehicleStatus.Inactive))
            }
        ];
    }

    private static IReadOnlyList<ChartDataPointViewModel> BuildTopRouteData(
        IEnumerable<DashboardRouteTripRecord> trips) =>
        trips.GroupBy(trip => new
        {
            trip.RouteId,
            trip.Origin,
            trip.Destination
        })
            .Select(group => new ChartDataPointViewModel
            {
                Label = $"{group.Key.Origin} – {group.Key.Destination}",
                Value = group.Count()
            })
            .OrderByDescending(item => item.Value)
            .ThenBy(item => item.Label)
            .Take(5)
            .ToList();

    private static RecentOrderViewModel MapRecentOrder(
        DashboardRecentOrderRecord order) => new()
        {
            Id = order.Id,
            OrderCode = order.OrderCode,
            CustomerName = order.CustomerName,
            Route = $"{order.PickupLocation} → {order.DeliveryLocation}",
            CreatedAt = order.CreatedAt.ToOffset(VietnamOffset)
                .ToString("dd/MM/yyyy · HH:mm"),
            Status = GetOrderStatusDisplayName(order.Status),
            StatusCssClass = GetOrderStatusCssClass(order.Status)
        };

    private static DashboardAlertViewModel MapMaintenanceAlert(
        DashboardMaintenanceAlertRecord alert,
        DateTime today)
    {
        var days = (alert.MaintenanceDate.Date - today).Days;
        return new DashboardAlertViewModel
        {
            Code = alert.LicensePlate,
            Title = alert.MaintenanceType,
            DueText = FormatUpcomingDays(days),
            SeverityCssClass = GetUpcomingSeverity(days, dangerDays: 1, warningDays: 7)
        };
    }

    private static DashboardAlertViewModel MapLicenseAlert(
        DashboardLicenseAlertRecord alert,
        DateTime today)
    {
        var days = (alert.LicenseExpiryDate.Date - today).Days;
        return new DashboardAlertViewModel
        {
            Code = alert.DriverCode,
            Title = $"{alert.FullName} · Hạng {alert.LicenseClass}",
            DueText = FormatUpcomingDays(days),
            SeverityCssClass = GetUpcomingSeverity(days, dangerDays: 7, warningDays: 14)
        };
    }

    private static DashboardAlertViewModel MapLateOrder(
        DashboardLateOrderRecord alert,
        DateTime today)
    {
        var lateDays = Math.Max(1, (today - alert.ExpectedDeliveryDate.Date).Days);
        return new DashboardAlertViewModel
        {
            Code = alert.OrderCode,
            Title = $"{alert.PickupLocation} → {alert.DeliveryLocation}",
            DueText = $"Trễ {lateDays} ngày",
            SeverityCssClass = lateDays >= 7
                ? "alert-danger"
                : lateDays >= 3 ? "alert-warning" : "alert-info"
        };
    }

    private static decimal? CalculateChangePercent(decimal current, decimal previous) =>
        previous == 0
            ? null
            : Math.Round((current - previous) * 100m / previous, 1);

    private static bool IsInDateRange(
        DateTimeOffset value,
        DateTime dateFrom,
        DateTime dateToExclusive)
    {
        var localDate = value.ToOffset(VietnamOffset).Date;
        return localDate >= dateFrom && localDate < dateToExclusive;
    }

    private static decimal ToMillions(decimal value) =>
        Math.Round(value / 1_000_000m, 2);

    private static string FormatUpcomingDays(int days) => days switch
    {
        <= 0 => "Hôm nay",
        1 => "Ngày mai",
        _ => $"Còn {days} ngày"
    };

    private static string GetUpcomingSeverity(
        int days,
        int dangerDays,
        int warningDays) =>
        days <= dangerDays
            ? "alert-danger"
            : days <= warningDays ? "alert-warning" : "alert-info";

    private static string GetOrderStatusDisplayName(TransportOrderStatus status) =>
        status switch
        {
            TransportOrderStatus.PendingConfirmation => "Chờ xác nhận",
            TransportOrderStatus.Confirmed => "Đã xác nhận",
            TransportOrderStatus.AwaitingPickup => "Chờ lấy hàng",
            TransportOrderStatus.PickingUp => "Đang lấy hàng",
            TransportOrderStatus.InTransit => "Đang vận chuyển",
            TransportOrderStatus.Delivered => "Đã giao",
            TransportOrderStatus.Cancelled => "Đã hủy",
            _ => "Không xác định"
        };

    private static string GetOrderStatusCssClass(TransportOrderStatus status) =>
        status switch
        {
            TransportOrderStatus.PendingConfirmation => "status-warning",
            TransportOrderStatus.Confirmed => "status-primary",
            TransportOrderStatus.AwaitingPickup => "status-secondary",
            TransportOrderStatus.PickingUp => "status-info",
            TransportOrderStatus.InTransit => "status-info",
            TransportOrderStatus.Delivered => "status-success",
            TransportOrderStatus.Cancelled => "status-danger",
            _ => "status-secondary"
        };

    private static DateTimeOffset ToUtcStartOfDay(DateTime date) =>
        new DateTimeOffset(date.Date, VietnamOffset).ToUniversalTime();
}
