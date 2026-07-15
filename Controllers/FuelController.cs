using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Fuel;
using TransportLogisticsManagement.ViewModels.Fuel;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageFuel)]
[AutoValidateAntiforgeryToken]
public sealed class FuelController(IFuelTransactionService fuelService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] FuelTransactionIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await fuelService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await fuelService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await fuelService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        FuelTransactionFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await fuelService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        var result = await fuelService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await fuelService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        TempData["FuelSuccessMessage"] =
            "Thêm giao dịch nhiên liệu thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await fuelService.GetEditViewModelAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        FuelTransactionFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var exists = await fuelService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        var result = await fuelService.UpdateAsync(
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
            var exists = await fuelService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        TempData["FuelSuccessMessage"] =
            "Cập nhật giao dịch nhiên liệu thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await fuelService.SoftDeleteAsync(
            id,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        TempData[result.Succeeded ? "FuelSuccessMessage" : "FuelErrorMessage"] =
            result.Succeeded
                ? "Xóa giao dịch nhiên liệu thành công."
                : result.Errors.Values.FirstOrDefault() ??
                    "Không thể xóa giao dịch nhiên liệu.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException(
            "Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(FuelTransactionOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
