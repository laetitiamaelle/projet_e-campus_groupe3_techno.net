using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<Utilisateur> _signInManager;
    private readonly UserManager<Utilisateur> _userManager;
    private readonly eCampus.Core.Interfaces.IEmailService _email;
    private readonly AppDbContext _db;

    public AuthController(SignInManager<Utilisateur> signInManager, UserManager<Utilisateur> userManager, eCampus.Core.Interfaces.IEmailService email, AppDbContext db)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _email = email;
        _db = db;
    }

    public record LoginRequest(string Email, string MotDePasse, bool SeSouvenir = false);
    public record ActivationRequest(string Email, string Token, string NouveauMotDePasse);
    public record ResendInvitationRequest(string Email);
    public record UpdateProfileRequest(string Nom, string Prenom, string? Telephone);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.MotDePasse))
            return BadRequest(new { success = false, message = "Email et mot de passe sont requis." });

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return Unauthorized(new { success = false, message = "Identifiants invalides." });

        if (user.Statut != StatutCompte.ACTIF)
            return Unauthorized(new { success = false, message = "Votre compte n'est pas actif. Contactez l'administration." });

        if (user.EtablissementId.HasValue)
        {
            var etabActif = await _db.Etablissements.Where(e => e.Id == user.EtablissementId.Value).Select(e => e.EstActif).FirstOrDefaultAsync();
            if (!etabActif)
                return Unauthorized(new { success = false, message = "Votre établissement est suspendu. Contactez le super administrateur." });
        }

        var result = await _signInManager.PasswordSignInAsync(user, request.MotDePasse, request.SeSouvenir, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            user.DerniereConnexion = DateTime.UtcNow;
            user.EchecsConnexion = 0;
            await _userManager.UpdateAsync(user);

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(new
            {
                success = true,
                message = "Connexion reussie.",
                email = user.Email,
                nom = user.Nom,
                prenom = user.Prenom,
                statut = user.Statut.ToString(),
                roles
            });
        }

        if (result.IsLockedOut)
        {
            user.EchecsConnexion = await _userManager.GetAccessFailedCountAsync(user);
            await _userManager.UpdateAsync(user);
            return Unauthorized(new { success = false, message = "Compte temporairement verrouille apres plusieurs echecs. Reessayez plus tard." });
        }

        user.EchecsConnexion = await _userManager.GetAccessFailedCountAsync(user);
        await _userManager.UpdateAsync(user);
        return Unauthorized(new { success = false, message = "Identifiants invalides." });
    }

    [HttpPost("activation")]
    [AllowAnonymous]
    public async Task<IActionResult> Activer([FromBody] ActivationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NouveauMotDePasse))
            return BadRequest(new { success = false, message = "Email, token et nouveau mot de passe sont requis." });

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return BadRequest(new { success = false, message = "Lien d'activation invalide." });

        if (user.Statut == StatutCompte.ACTIF && user.EmailConfirmed)
            return BadRequest(new { success = false, message = "Ce compte est deja actif." });

        if (user.Statut == StatutCompte.DESACTIVE)
            return BadRequest(new { success = false, message = "Ce compte est desactive. Contactez l'administration." });

        if (string.IsNullOrWhiteSpace(user.JetonActivation) || user.DateExpirationJeton is null)
            return BadRequest(new { success = false, message = "Aucun jeton d'activation valide. Demandez un renvoi." });

        if (!string.Equals(user.JetonActivation, request.Token, StringComparison.Ordinal))
            return BadRequest(new { success = false, message = "Lien d'activation invalide." });

        if (user.DateExpirationJeton < DateTime.UtcNow)
            return BadRequest(new { success = false, message = "Le lien d'activation a expire. Demandez un renvoi." });

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await _userManager.ResetPasswordAsync(user, resetToken, request.NouveauMotDePasse);
        if (!reset.Succeeded)
            return BadRequest(new { success = false, message = string.Join("; ", reset.Errors.Select(e => e.Description)) });

        user.Statut = StatutCompte.ACTIF;
        user.EmailConfirmed = true;
        user.DoitChangerMotDePasse = false;
        user.JetonActivation = null;
        user.DateExpirationJeton = null;
        user.EchecsConnexion = 0;
        await _userManager.UpdateAsync(user);
        await _userManager.ResetAccessFailedCountAsync(user);

        return Ok(new { success = true, message = "Compte active. Vous pouvez maintenant vous connecter." });
    }

    [HttpPost("renvoyer-invitation")]
    [Authorize(Policy = "M0.Compte.RenvoyerInvitation")]
    public async Task<IActionResult> RenvoyerInvitation([FromBody] ResendInvitationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { success = false, message = "Email requis." });

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return NotFound(new { success = false, message = "Utilisateur introuvable." });

        if (user.Statut == StatutCompte.ACTIF)
            return BadRequest(new { success = false, message = "Ce compte est deja actif." });
        if (user.Statut == StatutCompte.DESACTIVE)
            return BadRequest(new { success = false, message = "Compte desactive. Reactivez-le avant de renvoyer une invitation." });

        user.JetonActivation = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
        user.DateExpirationJeton = DateTime.UtcNow.AddDays(7);
        await _userManager.UpdateAsync(user);

        var activationLink = $"{Request.Scheme}://{Request.Host}/Account/Activation?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(user.JetonActivation!)}";

        var activationBody = $@"<p style='margin-top:0;'>Bonjour <strong>{System.Net.WebUtility.HtmlEncode(user.Prenom)} {System.Net.WebUtility.HtmlEncode(user.Nom)}</strong>,</p>
            <p>Un nouveau lien d'activation a été généré pour votre compte e-Campus. Il est valide 7 jours.</p>
            {eCampus.Web.Services.EmailTemplates.Button("Activer mon compte", activationLink)}
            <p style='margin-top:16px;margin-bottom:0;color:#64748b;font-size:13px;'>Si le bouton ne fonctionne pas, copiez ce lien :<br/><span style='word-break:break-all;'>{System.Net.WebUtility.HtmlEncode(activationLink)}</span></p>";
        await _email.EnvoyerAsync(user.Email!,
            "Activation de votre compte e-Campus (nouveau lien)",
            eCampus.Web.Services.EmailTemplates.Wrap("Activation de votre compte", "Nouveau lien d'activation e-Campus", activationBody));

        return Ok(new { success = true, message = "Invitation renvoyee." });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Ok(new { success = true, message = "Deconnexion reussie." });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized(new { success = false, message = "Non authentifie." });

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new
        {
            success = true,
            email = user.Email,
            nom = user.Nom,
            prenom = user.Prenom,
            telephone = user.Telephone,
            statut = user.Statut.ToString(),
            etablissementId = user.EtablissementId,
            doitChangerMotDePasse = user.DoitChangerMotDePasse,
            roles
        });
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized(new { success = false, message = "Non authentifie." });

        if (string.IsNullOrWhiteSpace(request.Nom) || string.IsNullOrWhiteSpace(request.Prenom))
            return BadRequest(new { success = false, message = "Nom et prenom sont requis." });

        user.Nom = request.Nom.Trim();
        user.Prenom = request.Prenom.Trim();
        user.Telephone = string.IsNullOrWhiteSpace(request.Telephone) ? null : request.Telephone.Trim();
        user.PhoneNumber = user.Telephone;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { success = false, message = string.Join("; ", result.Errors.Select(e => e.Description)) });

        return Ok(new { success = true, message = "Profil mis a jour.", nom = user.Nom, prenom = user.Prenom, telephone = user.Telephone });
    }
}
