using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Routes;
using TransportLogisticsManagement.ViewModels.Routes;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageRoutes)]
[AutoValidateAntiforgeryToken]
public sealed class RoutesController(ITransportRouteService routeService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] TransportRouteIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await routeService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await routeService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(routeService.GetCreateViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        TransportRouteFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        var result = await routeService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            return View(viewModel);
        }

        TempData["RouteSuccessMessage"] = "Thêm tuyến đường thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await routeService.GetEditViewModelAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        TransportRouteFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        var result = await routeService.UpdateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            return View(viewModel);
        }

        TempData["RouteSuccessMessage"] = "Cập nhật tuyến đường thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await routeService.SoftDeleteAsync(
            id,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["RouteErrorMessage"] =
                result.Errors.Values.FirstOrDefault() ?? "Không thể xóa tuyến đường.";
            return RedirectToAction(nameof(Index));
        }

        TempData["RouteSuccessMessage"] = "Xóa tuyến đường thành công.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(TransportRouteOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
