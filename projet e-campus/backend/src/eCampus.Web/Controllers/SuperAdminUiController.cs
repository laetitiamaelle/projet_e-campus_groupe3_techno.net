using System.ComponentModel.DataAnnotations;
using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Core.Interfaces;
using eCampus.Infrastructure.Data;
using eCampus.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[Authorize(Roles = "SuperAdministrateur")]
public class SuperAdminUiController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<Utilisateur> _users;
    private readonly IEmailService _email;

    public SuperAdminUiController(AppDbContext db, UserManager<Utilisateur> users, IEmailService email)
    {
        _db = db;
        _users = users;
        _email = email;
    }

    [HttpGet("/superadmin")]
    public async Task<IActionResult> Dashboard()
    {
        var prenom = User.FindFirst("prenom")?.Value;
        if (string.IsNullOrWhiteSpace(prenom))
            prenom = User.Identity?.Name?.Split('@')[0] ?? "Utilisateur";

        var etabs = await _db.Etablissements
            .OrderByDescending(e => e.Id)
            .Select(e => new EtablissementListItemVm
            {
                Id = e.Id,
                Nom = e.Nom,
                Adresse = e.Adresse,
                Email = e.Email,
                Telephone = e.Telephone,
                EstActif = e.EstActif,
                UtilisateursCount = _db.Users.Count(u => u.EtablissementId == e.Id)
            })
            .ToListAsync();

        await PopulateAdminsAsync(etabs);

        var vm = new DashboardViewModel
        {
            Prenom = prenom,
            EtablissementsCount = etabs.Count,
            UtilisateursActifsCount = await _db.Users.CountAsync(u => u.Statut == StatutCompte.ACTIF),
            UtilisateursTotalCount = await _db.Users.CountAsync(),
            ComptesInactifsCount = await _db.Users.CountAsync(u => u.Statut == StatutCompte.DESACTIVE),
            AdminsCount = (await _users.GetUsersInRoleAsync("Administrateur")).Count,
            Recents = etabs.Take(5).ToList(),
            Activite7Jours = await BuildActivite7JoursAsync()
        };

        ViewData["Title"] = "Vue d'ensemble";
        return View(vm);
    }

    [HttpGet("/superadmin/etablissements")]
    public async Task<IActionResult> Etablissements(string? q = null, bool showCreate = false, int? editId = null)
    {
        var vm = await BuildEtablissementsVm(q);
        vm.ShowCreateForm = showCreate;
        if (editId.HasValue)
        {
            var etab = await _db.Etablissements.FindAsync(editId.Value);
            if (etab != null)
            {
                vm.ShowEditForm = true;
                vm.Edit = new EditEtablissementVm
                {
                    Id = etab.Id,
                    Nom = etab.Nom,
                    Adresse = etab.Adresse,
                    Telephone = etab.Telephone,
                    Email = etab.Email
                };
            }
        }
        ViewData["Title"] = "Établissements";
        return View(vm);
    }

    [HttpPost("/superadmin/etablissements")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreerEtablissement([Bind(Prefix = "Create")] CreateEtablissementVm create, string? q = null)
    {
        var nom = (create.Nom ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nom))
            ModelState.AddModelError("Create.Nom", "Le nom de l'établissement est requis.");

        if (!string.IsNullOrWhiteSpace(nom))
        {
            var exists = await _db.Etablissements.AnyAsync(e => e.Nom == nom);
            if (exists)
                ModelState.AddModelError("Create.Nom", "Un établissement avec ce nom existe déjà.");
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildEtablissementsVm(q);
            invalidVm.Create = create;
            invalidVm.ShowCreateForm = true;
            invalidVm.ErrorMessage = "Veuillez corriger les erreurs du formulaire.";
            ViewData["Title"] = "Établissements";
            return View("Etablissements", invalidVm);
        }

        var etab = new Etablissement
        {
            Nom = nom,
            Adresse = string.IsNullOrWhiteSpace(create.Adresse) ? null : create.Adresse.Trim(),
            Telephone = string.IsNullOrWhiteSpace(create.Telephone) ? null : create.Telephone.Trim(),
            Email = string.IsNullOrWhiteSpace(create.Email) ? null : create.Email.Trim(),
            EstActif = true
        };

        _db.Etablissements.Add(etab);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Établissement créé avec succès.";
        return RedirectToAction(nameof(Etablissements), new { q });
    }

    [HttpPost("/superadmin/etablissements/{id:int}/modifier")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModifierEtablissement(int id, [Bind(Prefix = "Edit")] EditEtablissementVm edit, string? q = null)
    {
        var etab = await _db.Etablissements.FindAsync(id);
        if (etab == null) return NotFound();

        var nom = (edit.Nom ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nom))
            ModelState.AddModelError("Edit.Nom", "Le nom de l'établissement est requis.");

        if (!string.IsNullOrWhiteSpace(nom))
        {
            var exists = await _db.Etablissements.AnyAsync(e => e.Nom == nom && e.Id != id);
            if (exists)
                ModelState.AddModelError("Edit.Nom", "Un établissement avec ce nom existe déjà.");
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildEtablissementsVm(q);
            invalidVm.Edit = edit;
            invalidVm.Edit.Id = id;
            invalidVm.ShowEditForm = true;
            invalidVm.ErrorMessage = "Veuillez corriger les erreurs du formulaire.";
            ViewData["Title"] = "Établissements";
            return View("Etablissements", invalidVm);
        }

        etab.Nom = nom;
        etab.Adresse = string.IsNullOrWhiteSpace(edit.Adresse) ? null : edit.Adresse.Trim();
        etab.Telephone = string.IsNullOrWhiteSpace(edit.Telephone) ? null : edit.Telephone.Trim();
        etab.Email = string.IsNullOrWhiteSpace(edit.Email) ? null : edit.Email.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = "Établissement modifié avec succès.";
        return RedirectToAction(nameof(Etablissements), new { q });
    }

    [HttpPost("/superadmin/etablissements/{id:int}/statut")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatutEtablissement(int id, string actionType, string? q = null, string? motif = null)
    {
        var etab = await _db.Etablissements.FindAsync(id);
        if (etab == null) return NotFound();

        if (actionType == "suspendre")
        {
            etab.EstActif = false;
            etab.Statut = StatutEtablissement.SUSPENDU;
            etab.DateSuspension = DateTime.UtcNow;
            etab.MotifSuspension = string.IsNullOrWhiteSpace(motif) ? null : motif.Trim();
            await _db.SaveChangesAsync();

            var emailed = 0;
            var targets = new List<string>();
            if (!string.IsNullOrWhiteSpace(etab.Email)) targets.Add(etab.Email!);

            // notifier aussi l'admin de l'établissement (s'il existe)
            var admin = (await _users.GetUsersInRoleAsync("Administrateur"))
                .OfType<Administrateur>()
                .FirstOrDefault(a => a.EtablissementId == etab.Id && !string.IsNullOrWhiteSpace(a.Email));
            if (admin?.Email != null) targets.Add(admin.Email);

            foreach (var to in targets.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var body = $@"<p style='margin-top:0;'>Bonjour,</p>
                        <p>L'établissement <strong>{System.Net.WebUtility.HtmlEncode(etab.Nom)}</strong> a été suspendu sur la plateforme e-Campus.</p>
                        {(string.IsNullOrWhiteSpace(etab.MotifSuspension) ? "" : eCampus.Web.Services.EmailTemplates.InfoBox($"<div style='font-weight:600;color:#0f172a;margin-bottom:6px;'>Motif</div><div style='color:#64748b;'>{System.Net.WebUtility.HtmlEncode(etab.MotifSuspension)}</div>"))}
                        {eCampus.Web.Services.EmailTemplates.InfoBox("<div style='color:#991b1b;font-weight:600;'>Accès temporairement désactivé</div><div style='margin-top:6px;color:#64748b;'>Les comptes rattachés à cet établissement ne peuvent plus se connecter pour le moment. Pour toute question, contactez le super administrateur.</div>")}
                        <p style='margin-bottom:0;'>Cordialement,<br/>L'équipe e-Campus</p>";
                    await _email.EnvoyerAsync(to,
                        "Suspension de votre établissement sur e-Campus",
                        eCampus.Web.Services.EmailTemplates.Wrap("Suspension de votre établissement", "Votre établissement a été suspendu sur e-Campus", body));
                    emailed++;
                }
                catch { /* on continue */ }
            }

            TempData["Success"] = emailed > 0
                ? "Établissement suspendu. Les utilisateurs de l'établissement ne pourront plus se connecter. Notification email envoyée."
                : "Établissement suspendu. Les utilisateurs de l'établissement ne pourront plus se connecter." + (targets.Count == 0 ? " Aucun email à notifier." : " L'envoi de l'email a échoué.");
        }
        else if (actionType == "reactiver")
        {
            etab.EstActif = true;
            etab.Statut = StatutEtablissement.ACTIF;
            etab.DateSuspension = null;
            etab.MotifSuspension = null;
            await _db.SaveChangesAsync();

            var emailed = 0;
            var targets = new List<string>();
            if (!string.IsNullOrWhiteSpace(etab.Email)) targets.Add(etab.Email!);
            var admin = (await _users.GetUsersInRoleAsync("Administrateur"))
                .OfType<Administrateur>()
                .FirstOrDefault(a => a.EtablissementId == etab.Id && !string.IsNullOrWhiteSpace(a.Email));
            if (admin?.Email != null) targets.Add(admin.Email);

            foreach (var to in targets.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var body = $@"<p style='margin-top:0;'>Bonjour,</p>
                        <p>L'établissement <strong>{System.Net.WebUtility.HtmlEncode(etab.Nom)}</strong> a été réactivé sur la plateforme e-Campus.</p>
                        {eCampus.Web.Services.EmailTemplates.InfoBox("<div style='color:#166534;font-weight:600;'>Accès rétabli</div><div style='margin-top:6px;color:#64748b;'>Les utilisateurs rattachés peuvent reprendre l'utilisation normale de la plateforme.</div>")}
                        <p style='margin-bottom:0;'>Cordialement,<br/>L'équipe e-Campus</p>";
                    await _email.EnvoyerAsync(to,
                        "Réactivation de votre établissement sur e-Campus",
                        eCampus.Web.Services.EmailTemplates.Wrap("Réactivation de votre établissement", "Votre établissement a été réactivé sur e-Campus", body));
                    emailed++;
                }
                catch { }
            }

            TempData["Success"] = emailed > 0
                ? "Établissement réactivé. Notification email envoyée."
                : "Établissement réactivé.";
        }
        else
        {
            TempData["Error"] = "Action invalide.";
        }

        return RedirectToAction(nameof(Etablissements), new { q });
    }

    [HttpGet("/superadmin/administrateurs")]
    public async Task<IActionResult> Administrateurs(string? q = null, bool showCreate = false, string? editId = null)
    {
        var vm = await BuildAdminsVm(q);
        vm.ShowCreateForm = showCreate;
        if (!string.IsNullOrWhiteSpace(editId))
        {
            var user = await _users.FindByIdAsync(editId);
            if (user is Administrateur admin && await _users.IsInRoleAsync(admin, "Administrateur"))
            {
                vm.ShowEditForm = true;
                vm.EditAdmin = new EditAdminVm
                {
                    Id = admin.Id,
                    Nom = admin.Nom,
                    Prenom = admin.Prenom,
                    Email = admin.Email ?? "",
                    Telephone = admin.Telephone ?? admin.PhoneNumber,
                    EtablissementId = admin.EtablissementId
                };
            }
        }
        ViewData["Title"] = "Administrateurs";
        return View(vm);
    }

    [HttpPost("/superadmin/administrateurs")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreerAdministrateur([Bind(Prefix = "CreateAdmin")] CreateAdminVm createAdmin, string? q = null)
    {
        var missingField = string.IsNullOrWhiteSpace(createAdmin.Nom)
            || string.IsNullOrWhiteSpace(createAdmin.Prenom)
            || string.IsNullOrWhiteSpace(createAdmin.Email)
            || !createAdmin.EtablissementId.HasValue;

        if (string.IsNullOrWhiteSpace(createAdmin.Nom))
            ModelState.AddModelError("CreateAdmin.Nom", "Le nom est requis.");
        if (string.IsNullOrWhiteSpace(createAdmin.Prenom))
            ModelState.AddModelError("CreateAdmin.Prenom", "Le prénom est requis.");
        if (string.IsNullOrWhiteSpace(createAdmin.Email))
            ModelState.AddModelError("CreateAdmin.Email", "L'email est requis.");
        if (!createAdmin.EtablissementId.HasValue)
            ModelState.AddModelError("CreateAdmin.EtablissementId", "Veuillez sélectionner un établissement.");

        Etablissement? etab = null;
        if (createAdmin.EtablissementId.HasValue)
        {
            etab = await _db.Etablissements.FindAsync(createAdmin.EtablissementId.Value);
            if (etab == null)
                ModelState.AddModelError("CreateAdmin.EtablissementId", "Établissement introuvable.");
        }

        var email = (createAdmin.Email ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(email) && await _users.FindByEmailAsync(email) is not null)
            ModelState.AddModelError("CreateAdmin.Email", "Un compte existe déjà pour cet email.");

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildAdminsVm(q);
            invalidVm.CreateAdmin = createAdmin;
            invalidVm.ShowCreateForm = true;
            invalidVm.ErrorMessage = missingField
                ? "Veuillez remplir tous les champs."
                : "Veuillez corriger les erreurs du formulaire.";
            ViewData["Title"] = "Administrateurs";
            return View("Administrateurs", invalidVm);
        }

        var token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
        var admin = new Administrateur
        {
            Nom = createAdmin.Nom.Trim(),
            Prenom = createAdmin.Prenom.Trim(),
            Email = email,
            UserName = email,
            Telephone = string.IsNullOrWhiteSpace(createAdmin.Telephone) ? null : createAdmin.Telephone.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(createAdmin.Telephone) ? null : createAdmin.Telephone.Trim(),
            EtablissementId = etab!.Id,
            Statut = StatutCompte.EN_ATTENTE_ACTIVATION,
            DoitChangerMotDePasse = true,
            EmailConfirmed = false,
            JetonActivation = token,
            DateExpirationJeton = DateTime.UtcNow.AddDays(7)
        };

        // Mot de passe provisoire aléatoire jamais communiqué (choisi lors de l'activation).
        var secret = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)) + "aA1!";
        var create = await _users.CreateAsync(admin, secret);
        if (!create.Succeeded)
        {
            var invalidVm = await BuildAdminsVm(q);
            invalidVm.CreateAdmin = createAdmin;
            invalidVm.ShowCreateForm = true;
            invalidVm.ErrorMessage = string.Join(" ", create.Errors.Select(e => e.Description));
            ViewData["Title"] = "Administrateurs";
            return View("Administrateurs", invalidVm);
        }

        await _users.AddToRoleAsync(admin, "Administrateur");

        try
        {
            var activationLink = $"{Request.Scheme}://{Request.Host}/Account/Activation?email={Uri.EscapeDataString(admin.Email!)}&token={Uri.EscapeDataString(token)}";
            var body = $@"<p style='margin-top:0;'>Bonjour <strong>{System.Net.WebUtility.HtmlEncode(admin.Prenom)} {System.Net.WebUtility.HtmlEncode(admin.Nom)}</strong>,</p>
                <p>Un compte administrateur e-Campus a été créé pour l'établissement <strong>{System.Net.WebUtility.HtmlEncode(etab.Nom)}</strong>.</p>
                <p>Pour activer votre compte, choisissez votre mot de passe en cliquant sur le bouton ci-dessous. Ce lien est valable <strong>7 jours</strong>.</p>
                <p style='margin:20px 0;'>{eCampus.Web.Services.EmailTemplates.Button("Activer mon compte", activationLink)}</p>
                <p style='color:#64748b;font-size:13px;'>Si le bouton ne fonctionne pas, copiez ce lien :<br/><span style='word-break:break-all;'>{System.Net.WebUtility.HtmlEncode(activationLink)}</span></p>
                <p style='color:#64748b;font-size:13px;'>Pour des raisons de sécurité, aucun mot de passe n'est envoyé par email.</p>";
            await _email.EnvoyerAsync(admin.Email!,
                "Activez votre compte administrateur e-Campus",
                eCampus.Web.Services.EmailTemplates.Wrap("Activation de votre compte", "Activez votre compte administrateur e-Campus", body));
        }
        catch (Exception ex)
        {
            await _users.DeleteAsync(admin);
            var invalidVm = await BuildAdminsVm(q);
            invalidVm.CreateAdmin = createAdmin;
            invalidVm.ShowCreateForm = true;
            invalidVm.ErrorMessage = $"L'email d'activation n'a pas pu être envoyé. L'administrateur n'a pas été créé. Détail: {ex.Message}";
            ViewData["Title"] = "Administrateurs";
            return View("Administrateurs", invalidVm);
        }

        TempData["Success"] = "Administrateur créé. Email d'activation envoyé (lien valable 7 jours). Statut: en attente d'activation.";
        return RedirectToAction(nameof(Administrateurs), new { q });
    }

    [HttpPost("/superadmin/administrateurs/{id}/modifier")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModifierAdministrateur(string id, [Bind(Prefix = "EditAdmin")] EditAdminVm edit, string? q = null)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is not Administrateur admin || !await _users.IsInRoleAsync(admin, "Administrateur"))
            return NotFound();

        var missingField = string.IsNullOrWhiteSpace(edit.Nom)
            || string.IsNullOrWhiteSpace(edit.Prenom)
            || string.IsNullOrWhiteSpace(edit.Email)
            || !edit.EtablissementId.HasValue;

        if (string.IsNullOrWhiteSpace(edit.Nom))
            ModelState.AddModelError("EditAdmin.Nom", "Le nom est requis.");
        if (string.IsNullOrWhiteSpace(edit.Prenom))
            ModelState.AddModelError("EditAdmin.Prenom", "Le prénom est requis.");
        if (string.IsNullOrWhiteSpace(edit.Email))
            ModelState.AddModelError("EditAdmin.Email", "L'email est requis.");
        if (!edit.EtablissementId.HasValue)
            ModelState.AddModelError("EditAdmin.EtablissementId", "Veuillez sélectionner un établissement.");

        Etablissement? etab = null;
        if (edit.EtablissementId.HasValue)
        {
            etab = await _db.Etablissements.FindAsync(edit.EtablissementId.Value);
            if (etab == null)
                ModelState.AddModelError("EditAdmin.EtablissementId", "Établissement introuvable.");
        }

        var email = (edit.Email ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(email))
        {
            var existing = await _users.FindByEmailAsync(email);
            if (existing != null && existing.Id != admin.Id)
                ModelState.AddModelError("EditAdmin.Email", "Un compte existe déjà pour cet email.");
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildAdminsVm(q);
            invalidVm.EditAdmin = edit;
            invalidVm.EditAdmin.Id = id;
            invalidVm.ShowEditForm = true;
            invalidVm.ErrorMessage = missingField
                ? "Veuillez remplir tous les champs."
                : "Veuillez corriger les erreurs du formulaire.";
            ViewData["Title"] = "Administrateurs";
            return View("Administrateurs", invalidVm);
        }

        admin.Nom = edit.Nom.Trim();
        admin.Prenom = edit.Prenom.Trim();
        admin.Email = email;
        admin.UserName = email;
        admin.NormalizedEmail = email.ToUpperInvariant();
        admin.NormalizedUserName = email.ToUpperInvariant();
        admin.Telephone = string.IsNullOrWhiteSpace(edit.Telephone) ? null : edit.Telephone.Trim();
        admin.PhoneNumber = admin.Telephone;
        admin.EtablissementId = etab!.Id;

        var update = await _users.UpdateAsync(admin);
        if (!update.Succeeded)
        {
            var invalidVm = await BuildAdminsVm(q);
            invalidVm.EditAdmin = edit;
            invalidVm.EditAdmin.Id = id;
            invalidVm.ShowEditForm = true;
            invalidVm.ErrorMessage = string.Join(" ", update.Errors.Select(e => e.Description));
            ViewData["Title"] = "Administrateurs";
            return View("Administrateurs", invalidVm);
        }

        TempData["Success"] = "Administrateur modifié avec succès.";
        return RedirectToAction(nameof(Administrateurs), new { q });
    }

    [HttpPost("/superadmin/administrateurs/{id}/statut")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatutAdministrateur(string id, string actionType, string? q = null)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is not Administrateur admin || !await _users.IsInRoleAsync(admin, "Administrateur"))
            return NotFound();

        if (actionType == "suspendre")
        {
            admin.Statut = StatutCompte.DESACTIVE;
            admin.LockoutEnd = DateTimeOffset.MaxValue;
            await _users.UpdateAsync(admin);

            var emailed = false;
            if (!string.IsNullOrWhiteSpace(admin.Email))
            {
                try
                {
                    var body = $@"<p style='margin-top:0;'>Bonjour <strong>{System.Net.WebUtility.HtmlEncode(admin.Prenom)} {System.Net.WebUtility.HtmlEncode(admin.Nom)}</strong>,</p>
                        <p>Votre compte administrateur e-Campus a été suspendu.</p>
                        {eCampus.Web.Services.EmailTemplates.InfoBox("<div style='color:#991b1b;font-weight:600;'>Connexion temporairement bloquée</div><div style='margin-top:6px;color:#64748b;'>Vous ne pouvez plus vous connecter pour le moment. Pour toute question, contactez le super administrateur.</div>")}
                        <p style='margin-bottom:0;'>Cordialement,<br/>L'équipe e-Campus</p>";
                    await _email.EnvoyerAsync(admin.Email!,
                        "Suspension de votre compte administrateur e-Campus",
                        eCampus.Web.Services.EmailTemplates.Wrap("Suspension de votre compte administrateur", "Votre compte administrateur e-Campus a été suspendu", body));
                    emailed = true;
                }
                catch { emailed = false; }
            }

            TempData["Success"] = emailed ? "Administrateur suspendu. Un email a été envoyé." : "Administrateur suspendu. L'envoi de l'email a échoué.";
        }
        else if (actionType == "reactiver")
        {
            admin.Statut = StatutCompte.ACTIF;
            admin.LockoutEnd = null;
            admin.EmailConfirmed = true;
            await _users.UpdateAsync(admin);

            var emailed = false;
            if (!string.IsNullOrWhiteSpace(admin.Email))
            {
                try
                {
                    var body = $@"<p style='margin-top:0;'>Bonjour <strong>{System.Net.WebUtility.HtmlEncode(admin.Prenom)} {System.Net.WebUtility.HtmlEncode(admin.Nom)}</strong>,</p>
                        <p>Votre compte administrateur e-Campus a été réactivé.</p>
                        {eCampus.Web.Services.EmailTemplates.InfoBox("<div style='color:#166534;font-weight:600;'>Accès rétabli</div><div style='margin-top:6px;color:#64748b;'>Vous pouvez vous reconnecter à la plateforme.</div>")}
                        <p style='margin-bottom:0;'>Cordialement,<br/>L'équipe e-Campus</p>";
                    await _email.EnvoyerAsync(admin.Email!,
                        "Réactivation de votre compte administrateur e-Campus",
                        eCampus.Web.Services.EmailTemplates.Wrap("Réactivation de votre compte administrateur", "Votre compte administrateur e-Campus a été réactivé", body));
                    emailed = true;
                }
                catch { emailed = false; }
            }

            TempData["Success"] = emailed ? "Administrateur réactivé. Un email a été envoyé." : "Administrateur réactivé.";
        }
        else
        {
            TempData["Error"] = "Action invalide.";
        }

        return RedirectToAction(nameof(Administrateurs), new { q });
    }

    private async Task<EtablissementsPageViewModel> BuildEtablissementsVm(string? q)
    {
        var query = _db.Etablissements.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(e =>
                e.Nom.ToLower().Contains(term) ||
                (e.Adresse != null && e.Adresse.ToLower().Contains(term)) ||
                (e.Email != null && e.Email.ToLower().Contains(term)) ||
                (e.Telephone != null && e.Telephone.ToLower().Contains(term)));
        }

        var items = await query
            .OrderByDescending(e => e.Id)
            .Select(e => new EtablissementListItemVm
            {
                Id = e.Id,
                Nom = e.Nom,
                Adresse = e.Adresse,
                Email = e.Email,
                Telephone = e.Telephone,
                EstActif = e.EstActif,
                UtilisateursCount = _db.Users.Count(u => u.EtablissementId == e.Id)
            })
            .ToListAsync();

        await PopulateAdminsAsync(items);

        return new EtablissementsPageViewModel
        {
            Query = q,
            Etablissements = items,
            ActifsCount = await _db.Etablissements.CountAsync(e => e.EstActif),
            InactifsCount = await _db.Etablissements.CountAsync(e => !e.EstActif),
            SuccessMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string
        };
    }

    private async Task<AdminsPageViewModel> BuildAdminsVm(string? q)
    {
        var admins = (await _users.GetUsersInRoleAsync("Administrateur"))
            .OfType<Administrateur>()
            .OrderByDescending(a => a.DateCreation)
            .ToList();

        var etabNames = await _db.Etablissements.ToDictionaryAsync(e => e.Id, e => e.Nom);
        var assignedEtabIds = admins
            .Where(a => a.EtablissementId.HasValue)
            .Select(a => a.EtablissementId!.Value)
            .ToHashSet();

        var items = admins.Select(a => new AdminListItemVm
        {
            Id = a.Id,
            Nom = a.Nom,
            Prenom = a.Prenom,
            Email = a.Email ?? "",
            Telephone = a.Telephone ?? a.PhoneNumber,
            EtablissementId = a.EtablissementId ?? 0,
            EtablissementNom = a.EtablissementId.HasValue && etabNames.TryGetValue(a.EtablissementId.Value, out var nom) ? nom : "Non assigné",
            Statut = a.Statut
        }).ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            items = items.Where(a =>
                a.Nom.ToLowerInvariant().Contains(term) ||
                a.Prenom.ToLowerInvariant().Contains(term) ||
                a.Email.ToLowerInvariant().Contains(term) ||
                a.EtablissementNom.ToLowerInvariant().Contains(term) ||
                (a.Telephone ?? "").ToLowerInvariant().Contains(term)).ToList();
        }

        var etabOptions = await _db.Etablissements
            .OrderBy(e => e.Nom)
            .Select(e => new EtablissementOptionVm { Id = e.Id, Nom = e.Nom })
            .ToListAsync();

        // Lors de la création, ne proposer que les établissements sans administrateur déjà assigné.
        var createEtabOptions = etabOptions.Where(e => !assignedEtabIds.Contains(e.Id)).ToList();

        return new AdminsPageViewModel
        {
            Query = q,
            Admins = items,
            EtablissementOptions = etabOptions,
            CreateEtablissementOptions = createEtabOptions,
            EditEtablissementOptions = etabOptions,
            ActifsCount = admins.Count(a => a.Statut == StatutCompte.ACTIF),
            InactifsCount = admins.Count(a => a.Statut == StatutCompte.DESACTIVE),
            SuccessMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string
        };
    }

    private async Task PopulateAdminsAsync(List<EtablissementListItemVm> etabs)
    {
        var adminUsers = (await _users.GetUsersInRoleAsync("Administrateur")).OfType<Administrateur>().ToList();
        foreach (var e in etabs)
        {
            var admin = adminUsers.FirstOrDefault(a => a.EtablissementId == e.Id);
            if (admin != null)
                e.Administrateur = $"{admin.Prenom} {admin.Nom}".Trim();
        }
    }

    private async Task<List<DayActivityVm>> BuildActivite7JoursAsync()
    {
        var today = DateTime.UtcNow.Date;
        var from = today.AddDays(-6);

        var users = await _db.Users
            .Where(u => u.DateCreation >= from)
            .Select(u => u.DateCreation)
            .ToListAsync();

        var publications = await _db.Publications
            .Where(p => p.DatePublication >= from)
            .Select(p => p.DatePublication)
            .ToListAsync();

        var days = new List<DayActivityVm>();
        for (int i = 0; i < 7; i++)
        {
            var day = from.AddDays(i);
            var next = day.AddDays(1);
            var count = users.Count(d => d >= day && d < next) + publications.Count(d => d >= day && d < next);
            days.Add(new DayActivityVm
            {
                Label = day.ToString("ddd", new System.Globalization.CultureInfo("fr-FR")),
                Count = count
            });
        }
        return days;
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

        // shuffle
        for (int i = chars.Length - 1; i > 0; i--)
        {
            int j = System.Security.Cryptography.RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }
}
