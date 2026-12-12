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
[Route("api/super-admin")]
[Authorize]
public class SuperAdminApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<Utilisateur> _users;
    private readonly IEmailService _email;

    public SuperAdminApiController(AppDbContext db, UserManager<Utilisateur> users, IEmailService email)
    {
        _db = db;
        _users = users;
        _email = email;
    }

    public record CreateEtablissementRequest(string Nom, string? Adresse, string? Telephone, string? Email);
    public record CreateAdminRequest(string Nom, string Prenom, string Email, string? Telephone);

    [HttpGet("etablissements")]
    [Authorize(Policy = "M0.Etablissement.Creer")]
    public async Task<IActionResult> Etablissements()
    {
        var list = await _db.Etablissements
            .Select(e => new { e.Id, e.Nom, e.Adresse, e.Telephone, e.Email, e.EstActif })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("etablissements")]
    [Authorize(Policy = "M0.Etablissement.Creer")]
    public async Task<IActionResult> CreerEtablissement([FromBody] CreateEtablissementRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Nom))
            return BadRequest(new { success = false, message = "Le nom de l'etablissement est requis." });

        var exists = await _db.Etablissements.AnyAsync(e => e.Nom == req.Nom.Trim());
        if (exists) return BadRequest(new { success = false, message = "Un etablissement avec ce nom existe deja." });

        var etab = new Etablissement
        {
            Nom = req.Nom.Trim(),
            Adresse = string.IsNullOrWhiteSpace(req.Adresse) ? null : req.Adresse.Trim(),
            Telephone = string.IsNullOrWhiteSpace(req.Telephone) ? null : req.Telephone.Trim(),
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim(),
            EstActif = true
        };
        _db.Etablissements.Add(etab);
        await _db.SaveChangesAsync();

        return Ok(new { success = true, message = "Etablissement cree.", etablissement = new { etab.Id, etab.Nom, etab.Adresse, etab.Telephone, etab.Email, etab.EstActif } });
    }

    [HttpPost("etablissements/{etablissementId:int}/administrateurs")]
    [Authorize(Policy = "M0.Administrateur.Creer")]
    public async Task<IActionResult> CreerAdministrateur(int etablissementId, [FromBody] CreateAdminRequest req)
    {
        var etab = await _db.Etablissements.FindAsync(etablissementId);
        if (etab is null) return NotFound(new { success = false, message = "Etablissement introuvable." });

        if (string.IsNullOrWhiteSpace(req.Nom) || string.IsNullOrWhiteSpace(req.Prenom) || string.IsNullOrWhiteSpace(req.Email))
            return BadRequest(new { success = false, message = "Nom, prenom et email sont requis." });

        var email = req.Email.Trim();
        if (await _users.FindByEmailAsync(email) is not null)
            return BadRequest(new { success = false, message = "Un compte existe deja pour cet email." });

        var tempPassword = GenerateTempPassword(10);
        var admin = new Administrateur
        {
            Nom = req.Nom.Trim(),
            Prenom = req.Prenom.Trim(),
            Email = email,
            UserName = email,
            Telephone = string.IsNullOrWhiteSpace(req.Telephone) ? null : req.Telephone.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(req.Telephone) ? null : req.Telephone.Trim(),
            EtablissementId = etab.Id,
            Statut = StatutCompte.ACTIF,
            DoitChangerMotDePasse = false,
            EmailConfirmed = true
        };

        var create = await _users.CreateAsync(admin, tempPassword);
        if (!create.Succeeded)
            return BadRequest(new { success = false, message = string.Join("; ", create.Errors.Select(e => e.Description)) });

        await _users.AddToRoleAsync(admin, "Administrateur");

        try
        {
            var body = $@"<p style='margin-top:0;'>Bonjour <strong>{System.Net.WebUtility.HtmlEncode(admin.Prenom)} {System.Net.WebUtility.HtmlEncode(admin.Nom)}</strong>,</p>
                <p>Un compte administrateur e-Campus a été créé pour l'établissement <strong>{System.Net.WebUtility.HtmlEncode(etab.Nom)}</strong>.</p>
                {eCampus.Web.Services.EmailTemplates.InfoBox($"<div style='font-weight:700;color:#0f172a;margin-bottom:8px;'>Identifiants de connexion</div><div><span style='color:#64748b;'>Email :</span> <strong>{System.Net.WebUtility.HtmlEncode(admin.Email!)}</strong></div><div style='margin-top:6px;'><span style='color:#64748b;'>Mot de passe temporaire :</span> <strong style='font-size:16px;letter-spacing:.3px;'>{System.Net.WebUtility.HtmlEncode(tempPassword)}</strong></div>")}
                <p style='margin-bottom:0;'>Vous pouvez vous connecter immédiatement à la plateforme.</p>";
            await _email.EnvoyerAsync(admin.Email!,
                "Vos accès administrateur e-Campus",
                eCampus.Web.Services.EmailTemplates.Wrap("Vos accès administrateur e-Campus", "Vos identifiants de connexion e-Campus", body));
        }
        catch (Exception ex)
        {
            await _users.DeleteAsync(admin);
            return StatusCode(500, new { success = false, message = "L'email des identifiants n'a pas pu être envoyé. L'administrateur n'a pas été créé.", detail = ex.Message });
        }

        return Ok(new { success = true, message = "Administrateur créé. Identifiants envoyés par email. Statut: actif.", adminId = admin.Id, email = admin.Email, etablissementId = etab.Id, statut = admin.Statut.ToString() });
    }

    private static string GenerateTempPassword(int length = 10)
    {
        if (length > 10) length = 10; // règle demandée: max 10 caractères
        if (length < 8) length = 8;

        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string all = upper + lower + digits;

        Span<char> chars = stackalloc char[length];
        chars[0] = upper[System.Security.Cryptography.RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[System.Security.Cryptography.RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[System.Security.Cryptography.RandomNumberGenerator.GetInt32(digits.Length)];
        for (int i = 3; i < length; i++)
            chars[i] = all[System.Security.Cryptography.RandomNumberGenerator.GetInt32(all.Length)];

        for (int i = chars.Length - 1; i > 0; i--)
        {
            int j = System.Security.Cryptography.RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }
}
