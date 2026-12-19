using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Filters;

/// <summary>
/// Runs on every MVC action for signed-in users:
///  1. A deactivated (or deleted) account is signed out immediately.
///  2. A user with MustChangePassword is sent to the change-password page
///     until they change it (only the Account controller is reachable).
/// </summary>
public class AccountStatusFilter : IAsyncActionFilter
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountStatusFilter(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var principal = context.HttpContext.User;

        if (principal.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(principal);

            if (user is null || !user.IsActive)
            {
                await _signInManager.SignOutAsync();
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            var controller = context.RouteData.Values["controller"]?.ToString();
            if (user.MustChangePassword &&
                !string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new RedirectToActionResult("ChangePassword", "Account", null);
                return;
            }
        }

        await next();
    }
}
