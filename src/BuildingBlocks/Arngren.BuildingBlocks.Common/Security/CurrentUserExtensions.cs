using System.Security.Claims;

namespace Arngren.BuildingBlocks.Common.Security;

public static class CurrentUserExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirst(ArngrenClaims.Subject)?.Value
                  ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static Guid GetRequiredUserId(this ClaimsPrincipal principal) =>
        principal.GetUserId() ?? throw new UnauthorizedAccessException("The token does not contain a valid subject claim.");

    public static string? GetEmail(this ClaimsPrincipal principal) =>
        principal.FindFirst(ArngrenClaims.Email)?.Value;

    public static bool IsAdmin(this ClaimsPrincipal principal) =>
        principal.IsInRole(ArngrenRoles.Admin);
}
