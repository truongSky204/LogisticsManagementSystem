using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Services.Vehicles;
using TransportLogisticsManagement.ViewModels.Vehicles;

namespace TransportLogisticsManagement.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class VehiclesController(IVehicleService vehicleService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] VehicleIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await vehicleService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await vehicleService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await vehicleService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        VehicleFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await vehicleService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await vehicleService.CreateAsync(
            viewModel,
            GetCurrentActor(),
            cancellationToken);

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await vehicleService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["VehicleSuccessMessage"] = "Thêm phương tiện thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await vehicleService.GetEditViewModelAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        VehicleFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await vehicleService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await vehicleService.UpdateAsync(
            viewModel,
            GetCurrentActor(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await vehicleService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["VehicleSuccessMessage"] = "Cập nhật phương tiện thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await vehicleService.SoftDeleteAsync(
            id,
            GetCurrentActor(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["VehicleErrorMessage"] =
                result.Errors.Values.FirstOrDefault() ?? "Không thể xóa phương tiện.";
            return RedirectToAction(nameof(Index));
        }

        TempData["VehicleSuccessMessage"] = "Xóa phương tiện thành công.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentActor() =>
        User.Identity?.Name ?? "system";

    private void AddServiceErrors(VehicleOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
