using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Reports;
using TransportLogisticsManagement.ViewModels.Reports;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ViewReports)]
public sealed class ReportsController(IReportService reportService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] ReportQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await reportService.GetReportAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] ReportQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var result = await reportService.ExportExcelAsync(query, cancellationToken);
        return HandleExportResult(result, query);
    }

    [HttpGet]
    public async Task<IActionResult> ExportPdf(
        [FromQuery] ReportQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var result = await reportService.ExportPdfAsync(query, cancellationToken);
        return HandleExportResult(result, query);
    }

    private IActionResult HandleExportResult(
        ReportFileResult result,
        ReportQueryViewModel query)
    {
        if (result.Succeeded)
        {
            return File(result.Content, result.ContentType, result.FileName);
        }

        TempData["ReportErrorMessage"] = result.ErrorMessage ??
            "Không thể xuất báo cáo.";
        return RedirectToAction(nameof(Index), new
        {
            query.DateFrom,
            query.DateTo
        });
    }
}
