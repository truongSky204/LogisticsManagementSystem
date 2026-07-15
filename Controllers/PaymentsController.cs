using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Payments;
using TransportLogisticsManagement.ViewModels.Payments;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManagePayments)]
[AutoValidateAntiforgeryToken]
public sealed class PaymentsController(IPaymentService paymentService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] PaymentIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await paymentService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await paymentService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await paymentService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        PaymentFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await paymentService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        var result = await paymentService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await paymentService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        TempData["PaymentSuccessMessage"] = "Thêm thanh toán thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await paymentService.GetEditViewModelAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        PaymentFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var exists = await paymentService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        var result = await paymentService.UpdateAsync(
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
            var exists = await paymentService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        TempData["PaymentSuccessMessage"] = "Cập nhật thanh toán thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await paymentService.SoftDeleteAsync(
            id,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        TempData[result.Succeeded
            ? "PaymentSuccessMessage"
            : "PaymentErrorMessage"] = result.Succeeded
                ? "Xóa thanh toán thành công."
                : result.Errors.Values.FirstOrDefault() ??
                    "Không thể xóa thanh toán.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException(
            "Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(PaymentOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
