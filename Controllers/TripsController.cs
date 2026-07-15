using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Services.Trips;
using TransportLogisticsManagement.ViewModels.Trips;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageTrips)]
[AutoValidateAntiforgeryToken]
public sealed class TripsController(ITripService tripService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] TripIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await tripService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await tripService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await tripService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        TripFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await tripService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await tripService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await tripService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["TripSuccessMessage"] = "Thêm chuyến đi thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(
        int id,
        TripStatus status,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        var result = await tripService.UpdateStatusAsync(
            id,
            status,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["TripErrorMessage"] =
                result.Errors.Values.FirstOrDefault() ??
                "Không thể cập nhật trạng thái chuyến.";
        }
        else
        {
            TempData["TripSuccessMessage"] =
                $"Đã chuyển chuyến sang trạng thái {GetStatusDisplayName(status)}.";
        }

        return LocalRedirectOrIndex(returnUrl);
    }

    private IActionResult LocalRedirectOrIndex(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException(
            "Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(TripOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }

    private static string GetStatusDisplayName(TripStatus status) => status switch
    {
        TripStatus.InProgress => "Đang chạy",
        TripStatus.Completed => "Hoàn thành",
        TripStatus.Cancelled => "Đã hủy",
        _ => "Chưa bắt đầu"
    };
}
