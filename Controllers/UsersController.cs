using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Services.Users;
using TransportLogisticsManagement.ViewModels.Users;

namespace TransportLogisticsManagement.Controllers;

[Authorize(Policy = AuthorizationPolicies.ManageUsers)]
[AutoValidateAntiforgeryToken]
public sealed class UsersController(IUserService userService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] UserIndexQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var viewModel = await userService.GetIndexAsync(
            query,
            GetCurrentUserId(),
            cancellationToken);

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        string id,
        CancellationToken cancellationToken)
    {
        var viewModel = await userService.GetDetailsAsync(
            id,
            GetCurrentUserId(),
            cancellationToken);

        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await userService.GetCreateViewModelAsync(cancellationToken);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateUserViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await userService.PopulateRoleOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await userService.CreateAsync(
            viewModel,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await userService.PopulateRoleOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["UserSuccessMessage"] = "Tạo tài khoản thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        string id,
        CancellationToken cancellationToken)
    {
        var viewModel = await userService.GetEditViewModelAsync(
            id,
            GetCurrentUserId(),
            cancellationToken);

        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(
        string id,
        EditUserViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(id, viewModel.Id, StringComparison.Ordinal))
        {
            return BadRequest();
        }

        var currentUserId = GetCurrentUserId();
        viewModel.IsCurrentUser = string.Equals(
            id,
            currentUserId,
            StringComparison.Ordinal);

        if (!ModelState.IsValid)
        {
            await userService.PopulateRoleOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        var result = await userService.UpdateAsync(
            viewModel,
            currentUserId,
            GetIpAddress(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            await userService.PopulateRoleOptionsAsync(viewModel, cancellationToken);
            return View(viewModel);
        }

        TempData["UserSuccessMessage"] = "Cập nhật tài khoản thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AssignRole(
        string id,
        CancellationToken cancellationToken)
    {
        var viewModel = await userService.GetAssignRoleViewModelAsync(
            id,
            cancellationToken);

        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> AssignRole(
        string id,
        AssignRoleViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(id, viewModel.UserId, StringComparison.Ordinal))
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var populatedViewModel = await userService.GetAssignRoleViewModelAsync(
                id,
                cancellationToken);
            if (populatedViewModel is null)
            {
                return NotFound();
            }

            populatedViewModel.RoleName = viewModel.RoleName;
            return View(populatedViewModel);
        }

        var result = await userService.AssignRoleAsync(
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
            var populatedViewModel = await userService.GetAssignRoleViewModelAsync(
                id,
                cancellationToken);
            if (populatedViewModel is null)
            {
                return NotFound();
            }

            populatedViewModel.RoleName = viewModel.RoleName;
            return View(populatedViewModel);
        }

        TempData["UserSuccessMessage"] = "Phân quyền tài khoản thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleStatus(
        string id,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        if (!isActive.HasValue)
        {
            return BadRequest();
        }

        var result = await userService.SetStatusAsync(
            id,
            isActive.Value,
            GetCurrentUserId(),
            GetIpAddress(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["UserErrorMessage"] =
                result.Errors.Values.FirstOrDefault() ??
                "Không thể thay đổi trạng thái tài khoản.";
            return RedirectToAction(nameof(Index));
        }

        TempData["UserSuccessMessage"] = "Cập nhật trạng thái tài khoản thành công.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Không tìm thấy mã người dùng hiện tại.");

    private string? GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    private void AddServiceErrors(UserOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Value);
        }
    }
}
