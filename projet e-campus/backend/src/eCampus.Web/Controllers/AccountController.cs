using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using eCampus.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<Utilisateur> _signInManager;
    private readonly UserManager<Utilisateur> _userManager;
    private readonly AppDbContext _db;

    public AccountController(SignInManager<Utilisateur> signInManager, UserManager<Utilisateur> userManager, AppDbContext db)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.Users.FirstOrDefaultAsyncSafe(model.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Identifiants invalides.");
            return View(model);
        }

        if (user.Statut != StatutCompte.ACTIF)
        {
            ModelState.AddModelError(string.Empty, "Votre compte n'est pas actif. Contactez l'administration.");
            return View(model);
        }

        // Si l'établissement est suspendu, on bloque aussi les comptes rattachés (sauf superadmin sans établissement)
        if (user.EtablissementId.HasValue)
        {
            var etabActif = await _db.Etablissements
                .Where(e => e.Id == user.EtablissementId.Value)
                .Select(e => e.EstActif)
                .FirstOrDefaultAsync();
            if (!etabActif)
            {
                ModelState.AddModelError(string.Empty, "Votre établissement est suspendu. Contactez le super administrateur.");
                return View(model);
            }
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.MotDePasse,
            isPersistent: false,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            user.DerniereConnexion = DateTime.UtcNow;
            user.EchecsConnexion = 0;
            await _userManager.UpdateAsync(user);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            user.EchecsConnexion = await _userManager.GetAccessFailedCountAsync(user);
            await _userManager.UpdateAsync(user);
            ModelState.AddModelError(string.Empty, "Compte temporairement verrouillé après plusieurs échecs. Réessayez plus tard.");
            return View(model);
        }

        user.EchecsConnexion = await _userManager.GetAccessFailedCountAsync(user);
        await _userManager.UpdateAsync(user);
        ModelState.AddModelError(string.Empty, "Identifiants invalides.");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Activation(string? email = null, string? token = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new ActivationViewModel { Email = email ?? "", Token = token ?? "" });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activation(ActivationViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Lien d'activation invalide.");
            return View(model);
        }
        if (user.Statut == StatutCompte.ACTIF && user.EmailConfirmed)
        {
            ModelState.AddModelError(string.Empty, "Ce compte est déjà actif. Connectez-vous.");
            return View(model);
        }
        if (user.Statut == StatutCompte.DESACTIVE)
        {
            ModelState.AddModelError(string.Empty, "Ce compte est désactivé. Contactez l'administration.");
            return View(model);
        }
        if (string.IsNullOrWhiteSpace(user.JetonActivation) || user.DateExpirationJeton is null || !string.Equals(user.JetonActivation, model.Token, StringComparison.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Lien d'activation invalide. Demandez un nouveau lien à l'administration.");
            return View(model);
        }
        if (user.DateExpirationJeton < DateTime.UtcNow)
        {
            ModelState.AddModelError(string.Empty, "Le lien d'activation a expiré (7 jours). Demandez un nouveau lien à l'administration.");
            return View(model);
        }

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await _userManager.ResetPasswordAsync(user, resetToken, model.NouveauMotDePasse);
        if (!reset.Succeeded)
        {
            foreach (var e in reset.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        user.Statut = StatutCompte.ACTIF;
        user.EmailConfirmed = true;
        user.DoitChangerMotDePasse = false;
        user.JetonActivation = null;
        user.DateExpirationJeton = null;
        user.EchecsConnexion = 0;
        await _userManager.UpdateAsync(user);
        await _userManager.ResetAccessFailedCountAsync(user);

        TempData["ActivationSuccess"] = "Compte activé. Vous pouvez maintenant vous connecter.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ActivationParent(string? email = null, string? token = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        var vm = new ActivationParentViewModel { Email = email ?? "", Token = token ?? "" };
        ViewBag.LienInfo = null;
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(token))
        {
            var lien = await _db.LiensParentaux.Include(l => l.Etudiant).FirstOrDefaultAsync(l => l.EmailParent == email.Trim() && l.Jeton == token);
            if (lien != null) ViewBag.LienInfo = $"{lien.NomParent} (enfant : {lien.Etudiant?.Prenom} {lien.Etudiant?.Nom})";
        }
        return View(vm);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivationParent(ActivationParentViewModel model, string? nouveauMotDePasse, string? confirmerMotDePasse)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Token))
        {
            ModelState.AddModelError(string.Empty, "Lien invalide.");
            return View(model);
        }
        if (string.IsNullOrWhiteSpace(nouveauMotDePasse) || nouveauMotDePasse.Length < 8)
        {
            ModelState.AddModelError(string.Empty, "Le mot de passe doit contenir au moins 8 caractères.");
            return View(model);
        }
        if (nouveauMotDePasse != confirmerMotDePasse)
        {
            ModelState.AddModelError(string.Empty, "Les mots de passe ne correspondent pas.");
            return View(model);
        }

        var lien = await _db.LiensParentaux.Include(l => l.Etudiant).FirstOrDefaultAsync(l => l.EmailParent == model.Email.Trim() && l.Jeton == model.Token);
        if (lien == null)
        {
            ModelState.AddModelError(string.Empty, "Lien d'invitation invalide.");
            return View(model);
        }
        if (lien.DateExpiration < DateTime.UtcNow)
        {
            ModelState.AddModelError(string.Empty, "Le lien a expiré (7 jours). Contactez l'administration.");
            return View(model);
        }
        if (lien.Etudiant == null)
        {
            ModelState.AddModelError(string.Empty, "Lien parental invalide.");
            return View(model);
        }

        var existing = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (existing == null)
        {
            var parent = new Parent
            {
                Nom = lien.NomParent.Split(' ').LastOrDefault() ?? lien.NomParent,
                Prenom = string.Join(' ', lien.NomParent.Split(' ').SkipLast(1)),
                Email = lien.EmailParent.Trim(),
                UserName = lien.EmailParent.Trim(),
                Telephone = lien.TelephoneParent,
                PhoneNumber = lien.TelephoneParent,
                EtablissementId = lien.Etudiant.EtablissementId,
                Statut = StatutCompte.ACTIF,
                EmailConfirmed = true,
                DoitChangerMotDePasse = false
            };
            if (string.IsNullOrWhiteSpace(parent.Prenom)) { parent.Prenom = parent.Nom; parent.Nom = lien.NomParent; }
            var create = await _userManager.CreateAsync(parent, nouveauMotDePasse);
            if (!create.Succeeded)
            {
                foreach (var e in create.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return View(model);
            }
            await _userManager.AddToRoleAsync(parent, "Parent");
            existing = parent;
        }
        else
        {
            // Compte existant : permettre l'activation / définition du mot de passe si en attente
            if (existing.Statut == StatutCompte.DESACTIVE)
            {
                ModelState.AddModelError(string.Empty, "Ce compte est désactivé. Contactez l'administration.");
                return View(model);
            }
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(existing);
            var reset = await _userManager.ResetPasswordAsync(existing, resetToken, nouveauMotDePasse);
            if (!reset.Succeeded)
            {
                foreach (var e in reset.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return View(model);
            }
            existing.Statut = StatutCompte.ACTIF;
            existing.EmailConfirmed = true;
            existing.DoitChangerMotDePasse = false;
            existing.JetonActivation = null;
            existing.DateExpirationJeton = null;
            existing.EtablissementId ??= lien.Etudiant.EtablissementId;
            await _userManager.UpdateAsync(existing);
            if (!await _userManager.IsInRoleAsync(existing, "Parent"))
                await _userManager.AddToRoleAsync(existing, "Parent");
        }

        lien.Statut = StatutLien.ACTIF;
        lien.ParentId = existing.Id;
        lien.Jeton = null;
        lien.DateExpiration = null;
        await _db.SaveChangesAsync();

        TempData["ActivationSuccess"] = "Lien parental confirmé. Vous pouvez maintenant vous connecter.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfil(string? nom, string? prenom, string? telephone, string? returnUrl = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
        {
            TempData["ProfileError"] = "Le nom et le prénom sont requis.";
            return RedirectToLocal(returnUrl);
        }

        user.Nom = nom.Trim();
        user.Prenom = prenom.Trim();
        user.Telephone = string.IsNullOrWhiteSpace(telephone) ? null : telephone.Trim();
        user.PhoneNumber = user.Telephone; // garder cohérent

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            TempData["ProfileError"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToLocal(returnUrl);
        }

        // Rafraîchir les claims (nom/prénom/téléphone) dans le cookie
        await _signInManager.RefreshSignInAsync(user);
        TempData["ProfileSuccess"] = "Profil mis à jour.";
        return RedirectToLocal(returnUrl);
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Denied() => RedirectToAction(nameof(AccessDenied));
}

internal static class UserManagerLookupExtensions
{
    public static async Task<Utilisateur?> FirstOrDefaultAsyncSafe(this IQueryable<Utilisateur> query, string email)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            query.Where(u => u.NormalizedEmail == normalized));
    }
}
