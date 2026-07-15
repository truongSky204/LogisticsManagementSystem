using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Drivers;
using TransportLogisticsManagement.ViewModels.Drivers;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageDrivers)]
[AutoValidateAntiforgeryToken]
public sealed class DriversController(IDriverService driverService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] DriverIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await driverService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await driverService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await driverService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        DriverFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await driverService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await driverService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await driverService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["DriverSuccessMessage"] = "Thêm tài xế thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await driverService.GetEditViewModelAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        DriverFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await driverService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await driverService.UpdateAsync(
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
            await driverService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["DriverSuccessMessage"] = "Cập nhật tài xế thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await driverService.SoftDeleteAsync(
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
            TempData["DriverErrorMessage"] =
                result.Errors.Values.FirstOrDefault() ?? "Không thể xóa tài xế.";
            return RedirectToAction(nameof(Index));
        }

        TempData["DriverSuccessMessage"] = "Xóa tài xế thành công.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(DriverOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
