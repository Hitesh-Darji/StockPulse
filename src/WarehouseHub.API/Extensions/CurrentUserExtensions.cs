using System.Security.Claims;

namespace WarehouseHub.API.Extensions;

/// <summary>
/// Helpers for reading authenticated user context.
/// </summary>
public static class CurrentUserExtensions
{
    /// <summary>
    /// Gets current user id from JWT claims.
    /// </summary>
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        string? sub = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(ClaimTypes.Name)
            ?? user.FindFirstValue("sub");

        return int.TryParse(sub, out int userId) ? userId : null;
    }

    /// <summary>
    /// Gets current username from JWT claims.
    /// </summary>
    public static string GetUserName(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Name)
        ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? user.Identity?.Name
        ?? "system";
}
