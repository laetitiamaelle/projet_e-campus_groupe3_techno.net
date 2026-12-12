using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Infrastructure.Data;

/// <summary>
/// Applique les migrations puis crée les données de démarrage :
/// permissions, rôles, super-administrateur.
/// </summary>
public class DbSeeder
{
    private readonly AppDbContext _db;
    private readonly UserManager<Utilisateur> _users;
    private readonly RoleManager<Role> _roles;

    public DbSeeder(AppDbContext db, UserManager<Utilisateur> users, RoleManager<Role> roles)
    {
        _db = db;
        _users = users;
        _roles = roles;
    }

    public async Task SeedAsync()
    {
        await _db.Database.MigrateAsync();
        await SeedRolesAndPermissionsAsync();
        await SeedSuperAdminAsync();
    }

    private async Task SeedRolesAndPermissionsAsync()
    {
        if (await _db.Permissions.AnyAsync()) return;

        var permissions = new List<Permission>
        {
            new() { Code = "M0.Etablissement.Creer", Libelle = "Creer un etablissement", Module = "M0" },
            new() { Code = "M0.Administrateur.Creer", Libelle = "Creer un administrateur et lui attribuer un etablissement", Module = "M0" },
            new() { Code = "M0.Compte.Importer", Libelle = "Importer une liste de comptes", Module = "M0" },
            new() { Code = "M0.Compte.CreerUnitaire", Libelle = "Creer un compte unitaire", Module = "M0" },
            new() { Code = "M0.Compte.RenvoyerInvitation", Libelle = "Renvoyer une invitation", Module = "M0" },
            new() { Code = "M0.Compte.Desactiver", Libelle = "Desactiver / reactiver un compte", Module = "M0" },
            new() { Code = "M0.Role.Gerer", Libelle = "Gerer les roles et leurs permissions", Module = "M0" },
            new() { Code = "M0.Etablissement.Modifier", Libelle = "Modifier les informations de son etablissement", Module = "M0" },
            new() { Code = "M0.Annee.Gerer", Libelle = "Creer, modifier, ouvrir, cloturer une annee academique", Module = "M0" },
            new() { Code = "M0.Annee.Consulter", Libelle = "Consulter les annees academiques", Module = "M0" },
            new() { Code = "M0.Referentiel.Gerer", Libelle = "Ajouter / gerer les referentiels de l'annee", Module = "M0" },
            new() { Code = "M0.Referentiel.Consulter", Libelle = "Consulter les referentiels", Module = "M0" },
            new() { Code = "M0.Inscription.Gerer", Libelle = "Inscrire un etudiant en classe", Module = "M0" },
            new() { Code = "M0.Delegue.Gerer", Libelle = "Designer / retirer un delegue de classe", Module = "M0" },
            new() { Code = "M5.Publication.Publier", Libelle = "Publier un document", Module = "M5" },
            new() { Code = "M5.Publication.GererSiennes", Libelle = "Modifier / supprimer ses propres publications", Module = "M5" },
            new() { Code = "M5.Publication.Consulter", Libelle = "Consulter les publications autorisees", Module = "M5" },
            new() { Code = "M5.Publication.Telecharger", Libelle = "Telecharger un document", Module = "M5" }
        };
        _db.Permissions.AddRange(permissions);
        await _db.SaveChangesAsync();

        var matrix = new (string Role, string[] Codes)[]
        {
            ("SuperAdministrateur", new[] { "M0.Etablissement.Creer", "M0.Administrateur.Creer" }),
            ("Administrateur", new[]
            {
                "M0.Compte.Importer", "M0.Compte.CreerUnitaire", "M0.Compte.RenvoyerInvitation",
                "M0.Compte.Desactiver", "M0.Role.Gerer", "M0.Etablissement.Modifier",
                "M0.Annee.Gerer", "M0.Annee.Consulter", "M0.Referentiel.Gerer", "M0.Referentiel.Consulter",
                "M0.Inscription.Gerer", "M5.Publication.Publier", "M5.Publication.GererSiennes",
                "M5.Publication.Consulter", "M5.Publication.Telecharger"
            }),
            ("ResponsablePedagogique", new[]
            {
                "M0.Annee.Consulter", "M0.Referentiel.Gerer", "M0.Referentiel.Consulter",
                "M0.Inscription.Gerer", "M0.Delegue.Gerer",
                "M5.Publication.Publier", "M5.Publication.GererSiennes",
                "M5.Publication.Consulter", "M5.Publication.Telecharger"
            }),
            ("Enseignant", new[] { "M0.Referentiel.Consulter", "M5.Publication.Consulter", "M5.Publication.Telecharger" }),
            ("Etudiant", new[] { "M5.Publication.Consulter", "M5.Publication.Telecharger" }),
            ("Parent", new[] { "M5.Publication.Consulter", "M5.Publication.Telecharger" })
        };

        foreach (var (roleName, codes) in matrix)
        {
            if (!await _roles.RoleExistsAsync(roleName))
            {
                var createResult = await _roles.CreateAsync(new Role { Name = roleName, NormalizedName = roleName.ToUpperInvariant() });
                if (!createResult.Succeeded)
                    throw new InvalidOperationException($"Creation du role '{roleName}' echouee: {string.Join(", ", createResult.Errors.Select(e => e.Description))}");
            }

            var role = await _roles.FindByNameAsync(roleName)
                ?? throw new InvalidOperationException($"Role '{roleName}' introuvable apres creation.");

            foreach (var code in codes)
            {
                var permission = permissions.First(p => p.Code == code);
                var exists = await _db.RolePermissions.AnyAsync(rp => rp.RoleId == role.Id && rp.PermissionId == permission.Id);
                if (!exists)
                    _db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
            }
        }

        await _db.SaveChangesAsync();
    }

    private async Task SeedSuperAdminAsync()
    {
        const string email = "superadmin@ecampus.local";
        if (await _users.FindByEmailAsync(email) is not null) return;

        var superAdmin = new SuperAdministrateur
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Nom = "Plateforme",
            Prenom = "SuperAdmin",
            Statut = StatutCompte.ACTIF,
            DoitChangerMotDePasse = false
        };

        var result = await _users.CreateAsync(superAdmin, "SuperAdmin@2026!");
        if (result.Succeeded)
            await _users.AddToRoleAsync(superAdmin, "SuperAdministrateur");
    }
}
