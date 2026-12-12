using eCampus.Web.Security;
using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Core.Interfaces;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/admin/comptes")]
[RequireEtablissement]
public class AdminComptesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<Utilisateur> _users;
    private readonly IEmailService _email;

    public AdminComptesController(AppDbContext db, UserManager<Utilisateur> users, IEmailService email)
    {
        _db = db;
        _users = users;
        _email = email;
    }

    public record CreateCompteRequest(
        string Nom, string Prenom, string Email, string? Telephone, string Role,
        string? Matricule, string? ParentNom, string? ParentEmail, string? ParentTelephone, string? ParentTypeLien);

    [HttpGet]
    [Authorize(Policy = "M0.Compte.Importer")] // admin compte management permission
    public async Task<IActionResult> List()
    {
        var etabId = User.GetEtablissementId();
        var q = _db.Users.AsNoTracking().Where(u => u.EtablissementId == etabId);
        var list = await q.OrderBy(u => u.Nom).ThenBy(u => u.Prenom)
            .Select(u => new { u.Id, u.Nom, u.Prenom, u.Email, u.Telephone, statut = u.Statut.ToString(), u.DoitChangerMotDePasse, type = EF.Property<string>(u, "TypeUtilisateur") })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    [Authorize(Policy = "M0.Compte.CreerUnitaire")]
    public async Task<IActionResult> Create([FromBody] CreateCompteRequest req)
    {
        var etabId = User.GetEtablissementId();
        if (etabId is null) return Forbid();

        var role = (req.Role ?? "").Trim();
        var allowed = new[] { "Enseignant", "ResponsablePedagogique", "Etudiant" };
        if (!allowed.Contains(role, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Role invalide. Autorises: Enseignant, ResponsablePedagogique, Etudiant." });

        if (string.IsNullOrWhiteSpace(req.Nom) || string.IsNullOrWhiteSpace(req.Prenom) || string.IsNullOrWhiteSpace(req.Email))
            return BadRequest(new { success = false, message = "Nom, prenom, email requis." });

        if (await _users.FindByEmailAsync(req.Email.Trim()) is not null)
            return BadRequest(new { success = false, message = "Un compte existe deja pour cet email." });

        if (role.Equals("Etudiant", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(req.ParentNom) || string.IsNullOrWhiteSpace(req.ParentEmail) || string.IsNullOrWhiteSpace(req.ParentTelephone))
                return BadRequest(new { success = false, message = "Infos parent obligatoires pour un etudiant." });
        }

        Utilisateur user = role.ToLowerInvariant() switch
        {
            "etudiant" => new Etudiant { Matricule = string.IsNullOrWhiteSpace(req.Matricule) ? null : req.Matricule.Trim() },
            "enseignant" => new Enseignant(),
            "responsablepedagogique" => new ResponsablePedagogique(),
            _ => throw new InvalidOperationException()
        };

        user.Nom = req.Nom.Trim(); user.Prenom = req.Prenom.Trim();
        user.Email = req.Email.Trim(); user.UserName = req.Email.Trim();
        user.Telephone = string.IsNullOrWhiteSpace(req.Telephone) ? null : req.Telephone.Trim();
        user.PhoneNumber = user.Telephone;
        user.EtablissementId = etabId.Value;
        user.Statut = StatutCompte.EN_ATTENTE_ACTIVATION;
        user.DoitChangerMotDePasse = true;
        user.EmailConfirmed = false;
        user.JetonActivation = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
        user.DateExpirationJeton = DateTime.UtcNow.AddDays(7);

        var tempPassword = "Tmp!" + Guid.NewGuid().ToString("N") + "aA1";
        var create = await _users.CreateAsync(user, tempPassword);
        if (!create.Succeeded) return BadRequest(new { success = false, message = string.Join("; ", create.Errors.Select(e => e.Description)) });

        var normalizedRole = role.Equals("etudiant", StringComparison.OrdinalIgnoreCase) ? "Etudiant"
            : role.Equals("enseignant", StringComparison.OrdinalIgnoreCase) ? "Enseignant" : "ResponsablePedagogique";
        await _users.AddToRoleAsync(user, normalizedRole);

        if (user is Etudiant etudiant)
        {
            _db.LiensParentaux.Add(new LienParental
            {
                EtudiantId = etudiant.Id,
                NomParent = req.ParentNom!.Trim(),
                EmailParent = req.ParentEmail!.Trim(),
                TelephoneParent = req.ParentTelephone?.Trim(),
                TypeLien = (req.ParentTypeLien ?? "").ToLowerInvariant() switch { "pere" => TypeLien.PERE, "mere" => TypeLien.MERE, _ => TypeLien.TUTEUR },
                Statut = StatutLien.INVITE,
                Jeton = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)),
                DateExpiration = DateTime.UtcNow.AddDays(7)
            });
            await _db.SaveChangesAsync();
        }

        var baseUrl = $"{Request.Scheme}://{Request.Host}/api/auth/activation";
        var activationLink = $"{baseUrl}?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(user.JetonActivation!)}";
        try
        {
            await _email.EnvoyerAsync(user.Email!,
                "Activation de votre compte e-Campus",
                $"<p>Bonjour {System.Net.WebUtility.HtmlEncode(user.Prenom)} {System.Net.WebUtility.HtmlEncode(user.Nom)},</p>" +
                $"<p>Un compte e-Campus a ete cree pour vous. Activez-le ici : <a href=\"{activationLink}\">{activationLink}</a></p>");
        }
        catch { /* renvoi possible */ }

        return Ok(new { success = true, message = "Compte cree. Email d'activation envoye.", userId = user.Id, email = user.Email, statut = user.Statut.ToString() });
    }

    [HttpPost("{userId}/desactiver")]
    [Authorize(Policy = "M0.Compte.Desactiver")]
    public async Task<IActionResult> Desactiver(string userId)
    {
        var etabId = User.GetEtablissementId();
        var user = await _users.Users.FirstOrDefaultAsync(u => u.Id == userId && u.EtablissementId == etabId);
        if (user is null) return NotFound(new { success = false, message = "Utilisateur introuvable dans votre etablissement." });
        if (user is SuperAdministrateur) return BadRequest(new { success = false, message = "Action non autorisee." });

        user.Statut = StatutCompte.DESACTIVE;
        await _users.UpdateAsync(user);
        await _users.UpdateSecurityStampAsync(user); // invalide sessions/cookies
        return Ok(new { success = true, message = "Compte desactive." });
    }

    [HttpPost("{userId}/reactiver")]
    [Authorize(Policy = "M0.Compte.Desactiver")]
    public async Task<IActionResult> Reactiver(string userId)
    {
        var etabId = User.GetEtablissementId();
        var user = await _users.Users.FirstOrDefaultAsync(u => u.Id == userId && u.EtablissementId == etabId);
        if (user is null) return NotFound(new { success = false, message = "Utilisateur introuvable dans votre etablissement." });
        if (user.Statut == StatutCompte.EN_ATTENTE_ACTIVATION)
            return BadRequest(new { success = false, message = "Compte en attente d'activation. Renvoyez l'invitation." });

        user.Statut = StatutCompte.ACTIF;
        await _users.UpdateAsync(user);
        return Ok(new { success = true, message = "Compte reactive." });
    }
}
