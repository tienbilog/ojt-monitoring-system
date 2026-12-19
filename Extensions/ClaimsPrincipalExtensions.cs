using System.Security.Claims;

namespace OjtMonitoringSystem.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The signed-in user's Id (ApplicationUser.Id). Use this, never an Id from the URL or a form,
    /// to decide whose records a student or supervisor may see.
    /// </summary>
    public static string? GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier);
}
