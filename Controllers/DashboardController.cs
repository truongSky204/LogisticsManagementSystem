using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Services.Dashboard;

namespace TransportLogisticsManagement.Controllers;

public sealed class DashboardController(IDashboardService dashboardService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var viewModel = await dashboardService.GetDashboardAsync(cancellationToken);
        return View(viewModel);
    }
}
