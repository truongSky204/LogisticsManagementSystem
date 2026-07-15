using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TransportLogisticsManagement.Services.Users;
using TransportLogisticsManagement.ViewModels.Users;

namespace TransportLogisticsManagement.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class AccountController(IAccountService accountService) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting("Login")]
    public async Task<IActionResult> Login(
        LoginViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        var result = await accountService.LoginAsync(
            viewModel,
            GetIpAddress(),
            cancellationToken);

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            return View(viewModel);
        }

        if (!string.IsNullOrWhiteSpace(viewModel.ReturnUrl) &&
            Url.IsLocalUrl(viewModel.ReturnUrl))
        {
            return LocalRedirect(viewModel.ReturnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await accountService.LogoutAsync(
            GetCurrentUserIdOrNull(),
            GetIpAddress(),
            cancellationToken);

        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        var userId = GetCurrentUserIdOrNull();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await accountService.ChangePasswordAsync(
            userId,
            viewModel,
            GetIpAddress(),
            cancellationToken);

        if (result.IsNotFound)
        {
            return Challenge();
        }

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            return View(viewModel);
        }

        TempData["UserSuccessMessage"] = "Đổi mật khẩu thành công.";
        return RedirectToAction(nameof(ChangePassword));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        return View(new AccessDeniedViewModel { ReturnUrl = returnUrl });
    }

    private string? GetCurrentUserIdOrNull() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier);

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
