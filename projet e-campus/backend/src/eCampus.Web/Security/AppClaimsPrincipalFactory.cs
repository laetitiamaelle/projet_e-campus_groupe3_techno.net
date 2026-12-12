using System.Security.Claims;
using eCampus.Core.Entities.M0;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using eCampus.Infrastructure.Data;

namespace eCampus.Web.Security;

public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<Utilisateur, Role>
{
    private readonly AppDbContext _db;

    public AppClaimsPrincipalFactory(
        UserManager<Utilisateur> userManager,
        RoleManager<Role> roleManager,
        IOptions<IdentityOptions> optionsAccessor,
        AppDbContext db)
        : base(userManager, roleManager, optionsAccessor)
    {
        _db = db;
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Utilisateur user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim("uid", user.Id));
        identity.AddClaim(new Claim("statut", user.Statut.ToString()));
        identity.AddClaim(new Claim("prenom", user.Prenom ?? string.Empty));
        identity.AddClaim(new Claim("nom", user.Nom ?? string.Empty));
        identity.AddClaim(new Claim("display_name", $"{user.Prenom} {user.Nom}".Trim()));
        if (!string.IsNullOrWhiteSpace(user.Email))
            identity.AddClaim(new Claim("email_addr", user.Email));
        if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
            identity.AddClaim(new Claim("telephone", user.PhoneNumber!));
        if (user.EtablissementId.HasValue)
            identity.AddClaim(new Claim("etablissementId", user.EtablissementId.Value.ToString()));

        if (user.EtablissementId.HasValue)
        {
            var etabNom = await _db.Etablissements.Where(e => e.Id == user.EtablissementId.Value).Select(e => e.Nom).FirstOrDefaultAsync();
            if (!string.IsNullOrWhiteSpace(etabNom))
                identity.AddClaim(new Claim("etablissement_nom", etabNom));
        }

        var roleIds = await _db.UserRoles
            .Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.RoleId)
            .ToListAsync();

        var permissions = await _db.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.Permission!.Code)
            .Distinct()
            .ToListAsync();

        foreach (var code in permissions)
            identity.AddClaim(new Claim("permission", code));

        return identity;
    }
}
