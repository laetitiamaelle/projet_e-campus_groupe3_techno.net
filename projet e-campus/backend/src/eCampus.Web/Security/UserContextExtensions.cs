using System.Security.Claims;

namespace eCampus.Web.Security;

public static class UserContextExtensions
{
    public static string? GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue("uid") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

    public static int? GetEtablissementId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue("etablissementId");
        return int.TryParse(value, out var id) ? id : null;
    }

    public static bool IsSuperAdmin(this ClaimsPrincipal user) =>
        user.IsInRole("SuperAdministrateur");
}
