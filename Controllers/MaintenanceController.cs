using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Maintenance;
using TransportLogisticsManagement.ViewModels.Maintenance;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageMaintenance)]
[AutoValidateAntiforgeryToken]
public sealed class MaintenanceController(
    IMaintenanceService maintenanceService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] MaintenanceIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await maintenanceService.GetIndexAsync(
            query,
            cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await maintenanceService.GetDetailsAsync(
            id,
            cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await maintenanceService.GetCreateViewModelAsync(
            cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        MaintenanceFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await maintenanceService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        var result = await maintenanceService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await maintenanceService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        TempData["MaintenanceSuccessMessage"] =
            "Thêm bản ghi bảo trì thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await maintenanceService.GetEditViewModelAsync(
            id,
            cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        MaintenanceFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var exists = await maintenanceService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        var result = await maintenanceService.UpdateAsync(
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
            var exists = await maintenanceService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        TempData["MaintenanceSuccessMessage"] =
            "Cập nhật bản ghi bảo trì thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await maintenanceService.SoftDeleteAsync(
            id,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        TempData[result.Succeeded
            ? "MaintenanceSuccessMessage"
            : "MaintenanceErrorMessage"] = result.Succeeded
                ? "Xóa bản ghi bảo trì thành công."
                : result.Errors.Values.FirstOrDefault() ??
                    "Không thể xóa bản ghi bảo trì.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException(
            "Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(MaintenanceOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
