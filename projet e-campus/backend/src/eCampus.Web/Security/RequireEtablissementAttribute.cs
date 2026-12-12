using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace eCampus.Web.Security;

/// <summary>
/// S'assure que l'utilisateur authentifie est rattache a un etablissement (sauf SuperAdmin).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireEtablissementAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if (user.IsSuperAdmin()) return;

        if (user.GetEtablissementId() is null)
            context.Result = new ObjectResult(new { success = false, message = "Aucun etablissement rattache a ce compte." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
    }
}
