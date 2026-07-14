using TransportLogisticsManagement.ViewModels.Dashboard;

namespace TransportLogisticsManagement.Services.Dashboard;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default);
}
