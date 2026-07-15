using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Expenses;
using TransportLogisticsManagement.ViewModels.Expenses;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageExpenses)]
[AutoValidateAntiforgeryToken]
public sealed class ExpensesController(IExpenseService expenseService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] ExpenseIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await expenseService.GetIndexAsync(query, cancellationToken);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await expenseService.GetDetailsAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await expenseService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        ExpenseFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await expenseService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        var result = await expenseService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await expenseService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: false,
                cancellationToken);
            return View(viewModel);
        }

        TempData["ExpenseSuccessMessage"] = "Thêm chi phí thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        var viewModel = await expenseService.GetEditViewModelAsync(id, cancellationToken);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        ExpenseFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var exists = await expenseService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        var result = await expenseService.UpdateAsync(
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
            var exists = await expenseService.PopulateFormOptionsAsync(
                viewModel,
                isEdit: true,
                cancellationToken);
            return exists ? View(viewModel) : NotFound();
        }

        TempData["ExpenseSuccessMessage"] = "Cập nhật chi phí thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await expenseService.SoftDeleteAsync(
            id,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        TempData[result.Succeeded
            ? "ExpenseSuccessMessage"
            : "ExpenseErrorMessage"] = result.Succeeded
                ? "Xóa chi phí thành công."
                : result.Errors.Values.FirstOrDefault() ?? "Không thể xóa chi phí.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException(
            "Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(ExpenseOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
