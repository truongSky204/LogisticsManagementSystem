using TransportLogisticsManagement.ViewModels.Dashboard;

namespace TransportLogisticsManagement.Services.Dashboard;

public sealed class MockDashboardService : IDashboardService
{
    public Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var viewModel = new DashboardViewModel
        {
            LastUpdated = DateTime.Now,
            TotalVehicles = 128,
            ActiveVehicles = 96,
            VehiclesInMaintenance = 12,
            TotalDrivers = 115,
            TotalCustomers = 284,
            TotalTransportOrders = 1_248,
            OrdersInTransit = 38,
            CompletedOrders = 1_086,
            MonthlyRevenue = 3_820_000_000,
            MonthlyOperatingCost = 2_460_000_000,
            MonthlyRevenueData =
            [
                new() { Label = "Tháng 2", Value = 2_480 },
                new() { Label = "Tháng 3", Value = 2_860 },
                new() { Label = "Tháng 4", Value = 2_720 },
                new() { Label = "Tháng 5", Value = 3_150 },
                new() { Label = "Tháng 6", Value = 3_390 },
                new() { Label = "Tháng 7", Value = 3_820 }
            ],
            OrderStatusData =
            [
                new() { Label = "Chờ xác nhận", Value = 42 },
                new() { Label = "Đang vận chuyển", Value = 38 },
                new() { Label = "Đã giao", Value = 156 },
                new() { Label = "Đã hủy", Value = 8 }
            ],
            OperatingCostData =
            [
                new() { Label = "Nhiên liệu", Value = 1_180 },
                new() { Label = "Lương tài xế", Value = 620 },
                new() { Label = "Bảo trì", Value = 390 },
                new() { Label = "Cầu đường", Value = 170 },
                new() { Label = "Khác", Value = 100 }
            ],
            VehicleUtilizationData =
            [
                new() { Label = "Đang hoạt động", Value = 75 },
                new() { Label = "Sẵn sàng", Value = 15.6m },
                new() { Label = "Bảo trì", Value = 9.4m }
            ],
            TopRouteData =
            [
                new() { Label = "TP.HCM – Hà Nội", Value = 86 },
                new() { Label = "TP.HCM – Đà Nẵng", Value = 72 },
                new() { Label = "Hà Nội – Hải Phòng", Value = 58 },
                new() { Label = "Bình Dương – Đồng Nai", Value = 49 },
                new() { Label = "Đà Nẵng – Quy Nhơn", Value = 37 }
            ],
            RecentOrders =
            [
                new() { OrderCode = "DH-20260714-018", CustomerName = "Công ty Minh Long", Route = "TP.HCM → Đà Nẵng", CreatedAt = "14/07/2026 · 14:30", Status = "Đang vận chuyển", StatusCssClass = "status-info" },
                new() { OrderCode = "DH-20260714-017", CustomerName = "Nội thất An Phú", Route = "Bình Dương → Hà Nội", CreatedAt = "14/07/2026 · 13:45", Status = "Đã xác nhận", StatusCssClass = "status-primary" },
                new() { OrderCode = "DH-20260714-016", CustomerName = "Thực phẩm Đại Nam", Route = "Đồng Nai → Cần Thơ", CreatedAt = "14/07/2026 · 11:20", Status = "Chờ lấy hàng", StatusCssClass = "status-warning" },
                new() { OrderCode = "DH-20260714-015", CustomerName = "Vật liệu Thành Công", Route = "Hà Nội → Hải Phòng", CreatedAt = "14/07/2026 · 09:10", Status = "Đã giao", StatusCssClass = "status-success" },
                new() { OrderCode = "DH-20260714-014", CustomerName = "Điện máy Hoàng Gia", Route = "Đà Nẵng → Quy Nhơn", CreatedAt = "14/07/2026 · 08:35", Status = "Chờ xác nhận", StatusCssClass = "status-secondary" }
            ],
            MaintenanceAlerts =
            [
                new() { Code = "51D-883.42", Title = "Bảo dưỡng định kỳ", DueText = "Hôm nay", SeverityCssClass = "alert-danger" },
                new() { Code = "29H-615.08", Title = "Thay dầu động cơ", DueText = "Còn 2 ngày", SeverityCssClass = "alert-warning" },
                new() { Code = "43C-271.96", Title = "Kiểm tra hệ thống phanh", DueText = "Còn 4 ngày", SeverityCssClass = "alert-info" }
            ],
            LicenseAlerts =
            [
                new() { Code = "TX-0086", Title = "Nguyễn Văn Hùng · Hạng FC", DueText = "Còn 7 ngày", SeverityCssClass = "alert-danger" },
                new() { Code = "TX-0042", Title = "Trần Minh Khôi · Hạng C", DueText = "Còn 14 ngày", SeverityCssClass = "alert-warning" },
                new() { Code = "TX-0103", Title = "Lê Quốc Bảo · Hạng FC", DueText = "Còn 21 ngày", SeverityCssClass = "alert-info" }
            ],
            LateDeliveryAlerts =
            [
                new() { Code = "DH-20260713-042", Title = "Trễ 3 giờ · TP.HCM → Hà Nội", DueText = "Ưu tiên cao", SeverityCssClass = "alert-danger" },
                new() { Code = "DH-20260713-035", Title = "Trễ 1 giờ · Đà Nẵng → Huế", DueText = "Đang xử lý", SeverityCssClass = "alert-warning" },
                new() { Code = "DH-20260712-098", Title = "Trễ 45 phút · Cần Thơ → TP.HCM", DueText = "Đã liên hệ", SeverityCssClass = "alert-info" }
            ]
        };

        return Task.FromResult(viewModel);
    }
}
