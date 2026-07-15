using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.TransportOrders;
using TransportLogisticsManagement.ViewModels.TransportOrders;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageTransportOrders)]
[AutoValidateAntiforgeryToken]
public sealed class TransportOrdersController(
    ITransportOrderService orderService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] TransportOrderIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await orderService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await orderService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await orderService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        TransportOrderFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await orderService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        var result = await orderService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await orderService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        TempData["TransportOrderSuccessMessage"] =
            "Thêm đơn vận chuyển thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await orderService.GetEditViewModelAsync(
            id,
            cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        TransportOrderFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var exists = await orderService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        var result = await orderService.UpdateAsync(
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
            var exists = await orderService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        TempData["TransportOrderSuccessMessage"] =
            "Cập nhật đơn vận chuyển thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await orderService.CancelAsync(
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
            TempData["TransportOrderErrorMessage"] =
                result.Errors.Values.FirstOrDefault() ??
                "Không thể hủy đơn vận chuyển.";
            return RedirectToAction(nameof(Index));
        }

        TempData["TransportOrderSuccessMessage"] =
            "Hủy đơn vận chuyển thành công.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException(
            "Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(TransportOrderOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
