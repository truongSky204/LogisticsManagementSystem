using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Customers;
using TransportLogisticsManagement.ViewModels.Customers;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageCustomers)]
[AutoValidateAntiforgeryToken]
public sealed class CustomersController(ICustomerService customerService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] CustomerIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await customerService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await customerService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await customerService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CustomerFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await customerService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await customerService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await customerService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["CustomerSuccessMessage"] = "Thêm khách hàng thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await customerService.GetEditViewModelAsync(
            id,
            cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        CustomerFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await customerService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await customerService.UpdateAsync(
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
            await customerService.PopulateFormOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["CustomerSuccessMessage"] = "Cập nhật khách hàng thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await customerService.SoftDeleteAsync(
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
            TempData["CustomerErrorMessage"] =
                result.Errors.Values.FirstOrDefault() ?? "Không thể xóa khách hàng.";
            return RedirectToAction(nameof(Index));
        }

        TempData["CustomerSuccessMessage"] = "Xóa khách hàng thành công.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(CustomerOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
