using System.Security.Claims;

namespace PetShop.BackendV2.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The id of the authenticated user, taken from the JWT (never from the request body).
    /// </summary>
    public static string GetUserId(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? user.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException("User is not authenticated");

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole("Admin");

    /// <summary>
    /// True when the caller is the given user or an admin.
    /// </summary>
    public static bool IsSelfOrAdmin(this ClaimsPrincipal user, string userId)
        => user.IsAdmin() || string.Equals(user.GetUserId(), userId, StringComparison.OrdinalIgnoreCase);
}
