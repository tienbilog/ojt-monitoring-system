using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// MS-001 / US-001. Owner: Member A.
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // ---------- Login ----------

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);

        // Unknown email and deactivated accounts get the same generic message (E-001):
        // never reveal which part was wrong.
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, ErrorMessages.InvalidCredentials);
            return View(model);
        }

        // lockoutOnFailure: true -> locked after AppLimits.MaxFailedLoginAttempts failures.
        var result = await _signInManager.PasswordSignInAsync(
            user, model.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (user.MustChangePassword)
                return RedirectToAction(nameof(ChangePassword));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Index", "Home"); // Home sends each role to its dashboard
        }

        ModelState.AddModelError(string.Empty,
            result.IsLockedOut ? ErrorMessages.AccountLocked : ErrorMessages.InvalidCredentials);
        return View(model);
    }

    // ---------- Logout ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    // ---------- Change password (forced on first login) ----------

    [HttpGet]
    public async Task<IActionResult> ChangePassword()
    {
        var user = await _userManager.GetUserAsync(User);
        ViewData["Forced"] = user?.MustChangePassword ?? false;
        return View(new ChangePasswordViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));
        ViewData["Forced"] = user.MustChangePassword;

        if (!ModelState.IsValid) return View(model);

        // The new password must differ, otherwise the initial password would keep working (TS-13).
        if (model.NewPassword == model.CurrentPassword)
        {
            ModelState.AddModelError(nameof(model.NewPassword),
                "The new password must be different from the current password.");
            return View(model);
        }

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        user.MustChangePassword = false;
        await _userManager.UpdateAsync(user);
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Your password has been changed.";
        return RedirectToAction("Index", "Home");
    }

    // ---------- Access denied (E-013) ----------

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
