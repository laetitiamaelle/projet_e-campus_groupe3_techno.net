using eCampus.Core.Entities.M0;
using eCampus.Core.Entities.M5;
using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using eCampus.Web.Models;
using eCampus.Web.Security;
using eCampus.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[Authorize(Roles = "Administrateur,ResponsablePedagogique")]
[RequireEtablissement]
public class AdminUiController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<Utilisateur> _users;
    private readonly ImportComptesService _import;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public AdminUiController(AppDbContext db, UserManager<Utilisateur> users, ImportComptesService import, IWebHostEnvironment env, IConfiguration config)
    {
        _db = db;
        _users = users;
        _import = import;
        _env = env;
        _config = config;
    }

    private int EtabId => User.GetEtablissementId() ?? 0;

    [HttpGet("/admin")]
    public async Task<IActionResult> Dashboard()
    {
        var prenom = User.FindFirst("prenom")?.Value ?? "Administrateur";
        var etab = await _db.Etablissements.Where(e => e.Id == EtabId).Select(e => e.Nom).FirstOrDefaultAsync() ?? "Mon établissement";
        var anneeOuverte = await _db.AnneesAcademiques.Where(a => a.EtablissementId == EtabId && a.Statut == StatutAnnee.OUVERTE)
            .OrderByDescending(a => a.DateDebut).Select(a => a.Libelle).FirstOrDefaultAsync();

        var users = await _db.Users.Where(u => u.EtablissementId == EtabId).ToListAsync();

        var today = DateTime.UtcNow.Date;
        var from = today.AddDays(-6);
        var comptesParJour = await _db.Users
            .Where(u => u.EtablissementId == EtabId && u.DateCreation >= from)
            .GroupBy(u => u.DateCreation.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync();
        var pubsParJour = await _db.Publications
            .Where(p => p.Auteur!.EtablissementId == EtabId && p.DatePublication >= from)
            .GroupBy(p => p.DatePublication.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync();
        var activity = new List<DayActivityVm>();
        for (int i = 6; i >= 0; i--)
        {
            var day = today.AddDays(-i).Date;
            var label = day.ToString("ddd", new System.Globalization.CultureInfo("fr-FR"));
            label = string.IsNullOrWhiteSpace(label) ? day.ToString("dd/MM") : char.ToUpper(label[0]) + label.Substring(1).Replace(".", "");
            var count = comptesParJour.Where(x => x.Date == day).Sum(x => x.Count) + pubsParJour.Where(x => x.Date == day).Sum(x => x.Count);
            activity.Add(new DayActivityVm { Label = label, Count = count });
        }

        var vm = new AdminDashboardVm
        {
            Prenom = prenom,
            EtablissementNom = etab,
            UtilisateursCount = users.Count,
            UtilisateursActifsCount = users.Count(u => u.Statut == StatutCompte.ACTIF),
            ComptesInactifsCount = users.Count(u => u.Statut == StatutCompte.DESACTIVE),
            ComptesEnAttenteCount = users.Count(u => u.Statut == StatutCompte.EN_ATTENTE_ACTIVATION),
            ClassesCount = await _db.Classes.CountAsync(c => c.Filiere!.EtablissementId == EtabId),
            FilieresCount = await _db.Filieres.CountAsync(f => f.EtablissementId == EtabId),
            PublicationsCount = await _db.Publications.CountAsync(p => p.Auteur!.EtablissementId == EtabId),
            AnneeOuverteLibelle = anneeOuverte,
            Activite7Jours = activity
        };
        ViewData["Title"] = "Vue d'ensemble";
        return View(vm);
    }

    [HttpPost("/admin/etablissement")]
    [Authorize(Policy="M0.Etablissement.Modifier")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEtablissement(AdminEtablissementVm vm)
    {
        var etab = await _db.Etablissements.FirstOrDefaultAsync(e => e.Id == EtabId);
        if (etab == null) return NotFound();
        if (string.IsNullOrWhiteSpace(vm.Nom))
        {
            TempData["Error"] = "Le nom de l'établissement est requis.";
            return RedirectToAction(nameof(Annonces));
        }
        etab.Nom = vm.Nom.Trim();
        etab.Adresse = string.IsNullOrWhiteSpace(vm.Adresse) ? null : vm.Adresse.Trim();
        etab.Telephone = string.IsNullOrWhiteSpace(vm.Telephone) ? null : vm.Telephone.Trim();
        etab.Email = string.IsNullOrWhiteSpace(vm.Email) ? null : vm.Email.Trim();
        await _db.SaveChangesAsync();
        TempData["Success"] = "Informations de l'établissement mises à jour.";
        return RedirectToAction(nameof(Annonces));
    }

    [HttpGet("/admin/annees")]
    public async Task<IActionResult> Annees()
    {
        var annees = await _db.AnneesAcademiques.Where(a => a.EtablissementId == EtabId)
            .OrderByDescending(a => a.DateDebut)
            .Select(a => new AnneeItemVm { Id = a.Id, Libelle = a.Libelle, DateDebut = a.DateDebut, DateFin = a.DateFin, Statut = a.Statut })
            .ToListAsync();
        ViewData["Title"] = "Années académiques";
        ViewData["ActiveMenu"] = "annees";
        return View(new AdminAnneesVm { Annees = annees, SuccessMessage = TempData["Success"] as string, ErrorMessage = TempData["Error"] as string });
    }

    [HttpPost("/admin/annees")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreerAnnee([Bind(Prefix = "Create")] CreateAnneeVm create)
    {
        if (string.IsNullOrWhiteSpace(create.Libelle) || create.DateFin <= create.DateDebut)
        {
            TempData["Error"] = "Libellé requis et date de fin doit être après la date de début.";
            return RedirectToAction(nameof(Annees));
        }
        var exists = await _db.AnneesAcademiques.AnyAsync(a => a.EtablissementId == EtabId && a.Libelle == create.Libelle.Trim());
        if (exists) { TempData["Error"] = "Cette année existe déjà."; return RedirectToAction(nameof(Annees)); }

        _db.AnneesAcademiques.Add(new AnneeAcademique
        {
            Libelle = create.Libelle.Trim(),
            DateDebut = create.DateDebut,
            DateFin = create.DateFin,
            Statut = StatutAnnee.CREEE,
            EtablissementId = EtabId
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Année académique créée.";
        return RedirectToAction(nameof(Annees));
    }

    [HttpPost("/admin/annees/{id:int}/ouvrir")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OuvrirAnnee(int id)
    {
        var annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == id && a.EtablissementId == EtabId);
        if (annee == null) return NotFound();
        var dejaOuverte = await _db.AnneesAcademiques.AnyAsync(a => a.EtablissementId == EtabId && a.Statut == StatutAnnee.OUVERTE && a.Id != id);
        if (dejaOuverte) { TempData["Error"] = "Une autre année est déjà ouverte."; return RedirectToAction(nameof(Annees)); }
        annee.Statut = StatutAnnee.OUVERTE;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Année ouverte.";
        return RedirectToAction(nameof(Annees));
    }

    [HttpPost("/admin/annees/{id:int}/cloturer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloturerAnnee(int id)
    {
        var annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == id && a.EtablissementId == EtabId);
        if (annee == null) return NotFound();
        annee.Statut = StatutAnnee.CLOTUREE;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Année clôturée.";
        return RedirectToAction(nameof(Annees));
    }

    [HttpGet("/admin/comptes")]
    public async Task<IActionResult> Comptes(string? q = null)
    {
        var users = await _db.Users.Where(u => u.EtablissementId == EtabId).OrderByDescending(u => u.DateCreation).ToListAsync();
        var items = new List<CompteItemVm>();
        foreach (var u in users)
        {
            var roles = await _users.GetRolesAsync(u);
            var role = roles.FirstOrDefault() ?? "Utilisateur";
            if (role == "SuperAdministrateur" || role == "Administrateur") continue;
            var matricule = (u as Etudiant)?.Matricule;
            items.Add(new CompteItemVm { Id = u.Id, NomComplet = $"{u.Prenom} {u.Nom}".Trim(), Email = u.Email ?? "", Role = role, Statut = u.Statut, Matricule = matricule });
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLowerInvariant();
            items = items.Where(i => i.NomComplet.ToLowerInvariant().Contains(t) || i.Email.ToLowerInvariant().Contains(t) || i.Role.ToLowerInvariant().Contains(t) || (i.Matricule ?? "").ToLowerInvariant().Contains(t)).ToList();
        }

        var annees = await _db.AnneesAcademiques.Where(a => a.EtablissementId == EtabId)
            .OrderByDescending(a => a.DateDebut)
            .Select(a => new OptionVm { IntId = a.Id, Label = a.Libelle + " (" + a.Statut.ToString() + ")" })
            .ToListAsync();

        var details = TempData["ImportDetails"] as string;
        ViewData["Title"] = "Utilisateurs & invitations";
        ViewData["ActiveMenu"] = "comptes";
        return View(new AdminComptesVm
        {
            Comptes = items,
            Query = q,
            Annees = annees,
            SuccessMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string,
            ImportDetails = string.IsNullOrWhiteSpace(details) ? new List<string>() : details.Split("||").ToList()
        });
    }

    [HttpPost("/admin/comptes/import")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> ImportComptes(IFormFile? fichier, string? roleCible, int? anneeAcademiqueId)
    {
        if (fichier is null || fichier.Length == 0)
        {
            TempData["Error"] = "Veuillez sélectionner un fichier CSV.";
            return RedirectToAction(nameof(Comptes));
        }
        var ext = Path.GetExtension(fichier.FileName);
        if (!string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Le fichier doit être un CSV (.csv).";
            return RedirectToAction(nameof(Comptes));
        }
        if (string.IsNullOrWhiteSpace(roleCible))
        {
            TempData["Error"] = "Veuillez choisir le rôle à importer.";
            return RedirectToAction(nameof(Comptes));
        }

        var baseUrl = $"{Request.Scheme}://{Request.Host}/api/auth/activation";
        await using var stream = fichier.OpenReadStream();
        var result = await _import.ImporterAsync(stream, EtabId, baseUrl, roleCible, anneeAcademiqueId);
        TempData[result.Erreurs == 0 ? "Success" : "Error"] = $"Import terminé : {result.Crees} créé(s), {result.Erreurs} erreur(s).";
        TempData["ImportDetails"] = string.Join("||", result.Details.Take(30));
        return RedirectToAction(nameof(Comptes));
    }

    [HttpGet("/admin/comptes/modele-csv")]
    public IActionResult ModeleCsv(string role = "Etudiant")
    {
        string csv;
        string name;
        switch ((role ?? "").Trim().ToLowerInvariant())
        {
            case "enseignant":
                csv = "nom,prenom,email,telephone,specialite\nDoe,John,john.doe@example.com,690000000,Mathematiques\n";
                name = "modele_enseignants.csv";
                break;
            case "responsablepedagogique":
                csv = "nom,prenom,email,telephone\nDoe,Jane,jane.doe@example.com,690000001\n";
                name = "modele_responsables_pedagogiques.csv";
                break;
            default:
                csv = "nom,prenom,email,telephone,classe,parentNom,parentEmail,parentTelephone,parentTypeLien\nDoe,Jean,jean.doe@example.com,690000002,L1 Informatique A,Doe Paul,parent.doe@example.com,690000003,PERE\n";
                name = "modele_etudiants.csv";
                break;
        }
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", name);
    }

    [HttpPost("/admin/comptes/{id}/statut")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StatutCompteAction(string id, string actionType, string? q = null)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.EtablissementId == EtabId);
        if (user == null) return NotFound();
        if (actionType == "suspendre") { user.Statut = StatutCompte.DESACTIVE; user.LockoutEnd = DateTimeOffset.MaxValue; TempData["Success"] = "Compte suspendu."; }
        else if (actionType == "reactiver") { user.Statut = StatutCompte.ACTIF; user.EmailConfirmed = true; user.LockoutEnd = null; TempData["Success"] = "Compte réactivé."; }
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Comptes), new { q });
    }

    [HttpGet("/admin/referentiels")]
    public async Task<IActionResult> Referentiels(int? anneeId = null)
    {
        var annees = await _db.AnneesAcademiques.Where(a => a.EtablissementId == EtabId).OrderByDescending(a => a.DateDebut).ToListAsync();
        var selected = anneeId.HasValue ? annees.FirstOrDefault(a => a.Id == anneeId.Value) : annees.FirstOrDefault(a => a.Statut == StatutAnnee.OUVERTE) ?? annees.FirstOrDefault();

        var responsables = (await _users.GetUsersInRoleAsync("ResponsablePedagogique"))
            .Where(u => u.EtablissementId == EtabId)
            .OrderBy(u => u.Nom).ThenBy(u => u.Prenom)
            .Select(u => new OptionVm { Id = u.Id, Label = $"{u.Prenom} {u.Nom} ({u.Email})" })
            .ToList();

        var vm = new AdminReferentielsVm
        {
            Annees = annees.Select(a => new SimpleItemVm { Id = a.Id, Libelle = a.Libelle }).ToList(),
            Responsables = responsables,
            SelectedAnneeId = selected?.Id,
            SelectedAnneeLibelle = selected?.Libelle,
            SuccessMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string
        };

        if (selected != null)
        {
            var aid = selected.Id;
            vm.Filieres = await _db.Filieres.Where(f => f.EtablissementId == EtabId && f.AnneeAcademiqueId == aid).OrderBy(f => f.Code)
                .Select(f => new FiliereItemVm { Id = f.Id, Code = f.Code, Libelle = f.Libelle, Description = f.Description, DureeAnnees = f.DureeAnnees, Responsable = f.Responsable != null ? (f.Responsable.Prenom + " " + f.Responsable.Nom).Trim() : null }).ToListAsync();
            vm.Niveaux = await _db.Niveaux.Where(n => n.EtablissementId == EtabId && n.AnneeAcademiqueId == aid).OrderBy(n => n.Ordre)
                .Select(n => new NiveauItemVm { Id = n.Id, Libelle = n.Libelle, Ordre = n.Ordre, Description = n.Description, Cycle = n.Cycle }).ToListAsync();
            vm.Matieres = await _db.Matieres.Where(m => m.EtablissementId == EtabId && m.AnneeAcademiqueId == aid).OrderBy(m => m.Code)
                .Select(m => new MatiereItemVm { Id = m.Id, Code = m.Code, Libelle = m.Libelle, Credits = m.Credits, VolumeHoraire = m.VolumeHoraire, Description = m.Description }).ToListAsync();
            vm.Salles = await _db.Salles.Where(s => s.EtablissementId == EtabId && s.AnneeAcademiqueId == aid).OrderBy(s => s.Code)
                .Select(s => new SalleItemVm { Id = s.Id, Code = s.Code, Libelle = s.Libelle, Type = s.Type, Capacite = s.Capacite, Batiment = s.Batiment, Equipement = s.Equipement }).ToListAsync();
            vm.Classes = await _db.Classes.Where(c => c.Filiere!.EtablissementId == EtabId && c.AnneeAcademiqueId == aid)
                .OrderBy(c => c.Libelle)
                .Select(c => new ClasseItemVm { Id = c.Id, Libelle = c.Libelle, Filiere = c.Filiere!.Code, Niveau = c.Niveau!.Libelle, Annee = c.AnneeAcademique!.Libelle, EffectifPrevu = c.EffectifPrevu, SallePrincipale = c.SallePrincipale != null ? c.SallePrincipale.Code : null }).ToListAsync();
        }

        ViewData["Title"] = "Référentiels";
        ViewData["ActiveMenu"] = "structure";
        return View(vm);
    }

    [HttpPost("/admin/referentiels/filiere")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddFiliere(string code, string libelle, string? description, int? dureeAnnees, string? responsableId, int? anneeId)
    {
        if (anneeId == null || !await _db.AnneesAcademiques.AnyAsync(a => a.Id == anneeId && a.EtablissementId == EtabId)) { TempData["Error"] = "Sélectionnez une année académique valide."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(libelle)) { TempData["Error"] = "Code et libellé sont requis."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 10) { TempData["Error"] = "Le code filière ne doit pas dépasser 10 caractères."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (libelle.Trim().Length > 100) { TempData["Error"] = "Le libellé filière ne doit pas dépasser 100 caractères."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (await _db.Filieres.AnyAsync(f => f.EtablissementId == EtabId && f.AnneeAcademiqueId == anneeId && f.Code == code)) { TempData["Error"] = "Code filière déjà utilisé pour cette année."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (dureeAnnees.HasValue && (dureeAnnees < 1 || dureeAnnees > 8)) { TempData["Error"] = "La durée doit être entre 1 et 8 années."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (!string.IsNullOrWhiteSpace(responsableId))
        {
            var respOk = (await _users.GetUsersInRoleAsync("ResponsablePedagogique")).Any(u => u.Id == responsableId && u.EtablissementId == EtabId);
            if (!respOk) { TempData["Error"] = "Responsable pédagogique invalide."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        }
        _db.Filieres.Add(new Filiere { Code = code, Libelle = libelle.Trim(), Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(), DureeAnnees = dureeAnnees, ResponsableId = string.IsNullOrWhiteSpace(responsableId) ? null : responsableId, EtablissementId = EtabId, AnneeAcademiqueId = anneeId });
        await _db.SaveChangesAsync(); TempData["Success"] = "Filière ajoutée."; return RedirectToAction(nameof(Referentiels), new { anneeId });
    }

    [HttpPost("/admin/referentiels/niveau")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNiveau(string libelle, int ordre, string? description, string? cycle, int? anneeId)
    {
        if (anneeId == null || !await _db.AnneesAcademiques.AnyAsync(a => a.Id == anneeId && a.EtablissementId == EtabId)) { TempData["Error"] = "Sélectionnez une année académique valide."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (string.IsNullOrWhiteSpace(libelle)) { TempData["Error"] = "Le libellé du niveau est requis."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (ordre < 1) { TempData["Error"] = "L'ordre doit être >= 1."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (libelle.Trim().Length > 50) { TempData["Error"] = "Le libellé ne doit pas dépasser 50 caractères."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (await _db.Niveaux.AnyAsync(n => n.EtablissementId == EtabId && n.AnneeAcademiqueId == anneeId && n.Libelle.ToLower() == libelle.Trim().ToLower())) { TempData["Error"] = "Ce niveau existe déjà pour cette année."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        var cycles = new[] { "Licence", "Master", "Doctorat", "Formation continue" };
        if (!string.IsNullOrWhiteSpace(cycle) && !cycles.Contains(cycle)) { TempData["Error"] = "Cycle invalide."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        _db.Niveaux.Add(new Niveau { Libelle = libelle.Trim(), Ordre = ordre, Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(), Cycle = string.IsNullOrWhiteSpace(cycle) ? null : cycle, EtablissementId = EtabId, AnneeAcademiqueId = anneeId });
        await _db.SaveChangesAsync(); TempData["Success"] = "Niveau ajouté."; return RedirectToAction(nameof(Referentiels), new { anneeId });
    }

    [HttpPost("/admin/referentiels/matiere")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMatiere(string code, string libelle, int credits, int volumeHoraire, string? description, int? anneeId)
    {
        if (anneeId == null || !await _db.AnneesAcademiques.AnyAsync(a => a.Id == anneeId && a.EtablissementId == EtabId)) { TempData["Error"] = "Sélectionnez une année académique valide."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(libelle)) { TempData["Error"] = "Code et libellé sont requis."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 10) { TempData["Error"] = "Le code matière ne doit pas dépasser 10 caractères."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (libelle.Trim().Length > 100) { TempData["Error"] = "Le libellé matière ne doit pas dépasser 100 caractères."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (credits < 1 || credits > 30) { TempData["Error"] = "Les crédits doivent être entre 1 et 30."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (volumeHoraire < 1 || volumeHoraire > 300) { TempData["Error"] = "Le volume horaire doit être entre 1 et 300."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (await _db.Matieres.AnyAsync(m => m.EtablissementId == EtabId && m.AnneeAcademiqueId == anneeId && m.Code == code)) { TempData["Error"] = "Code matière déjà utilisé pour cette année."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        _db.Matieres.Add(new Matiere { Code = code, Libelle = libelle.Trim(), Credits = credits, VolumeHoraire = volumeHoraire, Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(), EtablissementId = EtabId, AnneeAcademiqueId = anneeId });
        await _db.SaveChangesAsync(); TempData["Success"] = "Matière ajoutée."; return RedirectToAction(nameof(Referentiels), new { anneeId });
    }

    [HttpPost("/admin/referentiels/salle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSalle(string code, string libelle, string type, int capacite, string? batiment, string? equipement, int? anneeId)
    {
        if (anneeId == null || !await _db.AnneesAcademiques.AnyAsync(a => a.Id == anneeId && a.EtablissementId == EtabId)) { TempData["Error"] = "Sélectionnez une année académique valide."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(libelle) || string.IsNullOrWhiteSpace(type)) { TempData["Error"] = "Code, libellé et type sont requis."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 10) { TempData["Error"] = "Le code salle ne doit pas dépasser 10 caractères."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (libelle.Trim().Length > 100) { TempData["Error"] = "Le libellé salle ne doit pas dépasser 100 caractères."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        var types = new[] { "Amphitheatre", "Salle de cours", "Salle informatique", "Salle TP", "Atelier", "Conference" };
        if (!types.Contains(type)) { TempData["Error"] = "Type de salle invalide."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (capacite < 1 || capacite > 500) { TempData["Error"] = "La capacité doit être entre 1 et 500."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        if (await _db.Salles.AnyAsync(x => x.EtablissementId == EtabId && x.AnneeAcademiqueId == anneeId && x.Code == code)) { TempData["Error"] = "Code salle déjà utilisé pour cette année."; return RedirectToAction(nameof(Referentiels), new { anneeId }); }
        _db.Salles.Add(new Salle { Code = code, Libelle = libelle.Trim(), Type = type, Capacite = capacite, Batiment = string.IsNullOrWhiteSpace(batiment) ? null : batiment.Trim(), Equipement = string.IsNullOrWhiteSpace(equipement) ? null : equipement.Trim(), EtablissementId = EtabId, AnneeAcademiqueId = anneeId });
        await _db.SaveChangesAsync(); TempData["Success"] = "Salle ajoutée."; return RedirectToAction(nameof(Referentiels), new { anneeId });
    }

    [HttpPost("/admin/referentiels/classe")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddClasse(string libelle, int filiereId, int niveauId, int anneeAcademiqueId, int? effectifPrevu, int? sallePrincipaleId)
    {
        if (string.IsNullOrWhiteSpace(libelle) || filiereId <= 0 || niveauId <= 0 || anneeAcademiqueId <= 0) { TempData["Error"] = "Année, filière, niveau et libellé sont requis."; return RedirectToAction(nameof(Referentiels), new { anneeId = anneeAcademiqueId }); }
        var filiere = await _db.Filieres.FirstOrDefaultAsync(f => f.Id == filiereId && f.EtablissementId == EtabId && f.AnneeAcademiqueId == anneeAcademiqueId);
        var niveau = await _db.Niveaux.FirstOrDefaultAsync(n => n.Id == niveauId && n.EtablissementId == EtabId && n.AnneeAcademiqueId == anneeAcademiqueId);
        var annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == anneeAcademiqueId && a.EtablissementId == EtabId);
        if (filiere == null || niveau == null || annee == null) { TempData["Error"] = "Référentiel invalide pour l'année sélectionnée."; return RedirectToAction(nameof(Referentiels), new { anneeId = anneeAcademiqueId }); }
        if (effectifPrevu.HasValue && effectifPrevu.Value < 0) { TempData["Error"] = "Effectif prévu invalide."; return RedirectToAction(nameof(Referentiels), new { anneeId = anneeAcademiqueId }); }
        if (sallePrincipaleId.HasValue)
        {
            var salleOk = await _db.Salles.AnyAsync(s => s.Id == sallePrincipaleId.Value && s.EtablissementId == EtabId && s.AnneeAcademiqueId == anneeAcademiqueId);
            if (!salleOk) { TempData["Error"] = "Salle principale invalide pour l'année sélectionnée."; return RedirectToAction(nameof(Referentiels), new { anneeId = anneeAcademiqueId }); }
        }
        var exists = await _db.Classes.AnyAsync(c => c.FiliereId == filiereId && c.NiveauId == niveauId && c.AnneeAcademiqueId == anneeAcademiqueId);
        if (exists) { TempData["Error"] = "Une classe existe déjà pour cette filière, ce niveau et cette année."; return RedirectToAction(nameof(Referentiels), new { anneeId = anneeAcademiqueId }); }

        _db.Classes.Add(new Classe { Libelle = libelle.Trim(), FiliereId = filiereId, NiveauId = niveauId, AnneeAcademiqueId = anneeAcademiqueId, EffectifPrevu = effectifPrevu, SallePrincipaleId = sallePrincipaleId });
        await _db.SaveChangesAsync(); TempData["Success"] = "Classe ajoutée."; return RedirectToAction(nameof(Referentiels), new { anneeId = anneeAcademiqueId });
    }

    [HttpGet("/admin/inscriptions")]
    public async Task<IActionResult> Inscriptions()
    {
        var etudiants = (await _users.GetUsersInRoleAsync("Etudiant")).OfType<Etudiant>().Where(e => e.EtablissementId == EtabId).OrderBy(e => e.Nom).ToList();
        var anneeOuverte = await _db.AnneesAcademiques.Where(a => a.EtablissementId == EtabId && a.Statut == StatutAnnee.OUVERTE).OrderByDescending(a => a.DateDebut).FirstOrDefaultAsync();
        var classes = await _db.Classes.Where(c => c.Filiere!.EtablissementId == EtabId && (anneeOuverte == null || c.AnneeAcademiqueId == anneeOuverte.Id))
            .OrderBy(c => c.Libelle).Select(c => new OptionVm { IntId = c.Id, Label = c.Libelle + " (" + c.AnneeAcademique!.Libelle + ")" }).ToListAsync();

        // Un étudiant ne peut être inscrit qu'une seule fois par année académique : on masque ceux déjà inscrits (année ouverte).
        var dejaInscritsIds = new HashSet<string>();
        if (anneeOuverte != null)
        {
            dejaInscritsIds = (await _db.Inscriptions
                .Where(i => i.AnneeAcademiqueId == anneeOuverte.Id && i.Etudiant!.EtablissementId == EtabId)
                .Select(i => i.EtudiantId)
                .ToListAsync()).ToHashSet();
        }
        var etudiantsDispo = etudiants.Where(e => !dejaInscritsIds.Contains(e.Id)).ToList();

        var inscriptions = await _db.Inscriptions
            .Where(i => i.Etudiant!.EtablissementId == EtabId)
            .OrderByDescending(i => i.DateInscription)
            .Select(i => new InscriptionItemVm { Id = i.Id, Etudiant = (i.Etudiant!.Prenom + " " + i.Etudiant.Nom).Trim(), Classe = i.Classe!.Libelle, Annee = i.AnneeAcademique!.Libelle, Statut = (i.Decision == DecisionInscription.EN_COURS ? "Actif" : i.Decision.ToString()) })
            .ToListAsync();

        ViewData["Title"] = "Inscriptions";
        ViewData["ActiveMenu"] = "inscriptions";
        return View(new AdminInscriptionsVm
        {
            Inscriptions = inscriptions,
            Etudiants = etudiantsDispo.Select(e => new OptionVm { Id = e.Id, Label = $"{e.Prenom} {e.Nom} ({e.Email})" }).ToList(),
            Classes = classes,
            SuccessMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string
        });
    }

    [HttpPost("/admin/inscriptions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddInscription(string etudiantId, int classeId)
    {
        if (string.IsNullOrWhiteSpace(etudiantId) || classeId <= 0) { TempData["Error"] = "Veuillez remplir tous les champs."; return RedirectToAction(nameof(Inscriptions)); }
        var classe = await _db.Classes.Include(c => c.AnneeAcademique).FirstOrDefaultAsync(c => c.Id == classeId && c.Filiere!.EtablissementId == EtabId);
        if (classe == null) { TempData["Error"] = "Classe invalide."; return RedirectToAction(nameof(Inscriptions)); }
        var etudiant = await _db.Users.OfType<Etudiant>().FirstOrDefaultAsync(e => e.Id == etudiantId && e.EtablissementId == EtabId);
        if (etudiant == null) { TempData["Error"] = "Étudiant invalide."; return RedirectToAction(nameof(Inscriptions)); }
        var exists = await _db.Inscriptions.AnyAsync(i => i.EtudiantId == etudiantId && i.AnneeAcademiqueId == classe.AnneeAcademiqueId);
        if (exists) { TempData["Error"] = "Cet étudiant est déjà inscrit pour cette année académique."; return RedirectToAction(nameof(Inscriptions)); }

        // Matricule: attribué automatiquement à la première inscription, puis immuable
        if (string.IsNullOrWhiteSpace(etudiant.Matricule))
        {
            var hasAnyInscription = await _db.Inscriptions.AnyAsync(i => i.EtudiantId == etudiantId);
            if (!hasAnyInscription)
            {
                etudiant.Matricule = await GenererMatriculeAsync(EtabId, DateTime.UtcNow);
            }
        }

        _db.Inscriptions.Add(new Inscription { EtudiantId = etudiantId, ClasseId = classeId, AnneeAcademiqueId = classe.AnneeAcademiqueId, DateInscription = DateTime.UtcNow, Decision = DecisionInscription.EN_COURS });
        await _db.SaveChangesAsync();
        TempData["Success"] = string.IsNullOrWhiteSpace(etudiant.Matricule)
            ? "Inscription enregistrée."
            : $"Inscription enregistrée. Matricule: {etudiant.Matricule}.";
        return RedirectToAction(nameof(Inscriptions));
    }

    private async Task<string> GenererMatriculeAsync(int etablissementId, DateTime dateInscription)
    {
        var etabNom = await _db.Etablissements.Where(e => e.Id == etablissementId).Select(e => e.Nom).FirstOrDefaultAsync() ?? "ETB";
        var prefix = new string(etabNom.Where(char.IsLetterOrDigit).Take(3).ToArray()).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(prefix)) prefix = "ETB";
        var year = dateInscription.Year;
        var basePrefix = $"{prefix}-{year}-";
        var existing = await _db.Users.OfType<Etudiant>()
            .Where(u => u.EtablissementId == etablissementId && u.Matricule != null && u.Matricule.StartsWith(basePrefix))
            .Select(u => u.Matricule!)
            .ToListAsync();

        var next = 1;
        foreach (var m in existing)
        {
            var parts = m.Split('-');
            if (parts.Length > 0 && int.TryParse(parts.Last(), out var n) && n >= next) next = n + 1;
        }

        string candidate;
        do
        {
            candidate = $"{basePrefix}{next:0000}";
            next++;
        } while (await _db.Users.OfType<Etudiant>().AnyAsync(u => u.Matricule == candidate));

        return candidate;
    }

    [HttpGet("/admin/annonces")]
    [Authorize(Policy="M5.Publication.Consulter")]
    public async Task<IActionResult> Annonces(string? cibleType = null, string? cibleValeur = null)
    {
        var userId = _users.GetUserId(User);
        var today = DateTime.UtcNow.Date;
        var q = _db.Publications
            .Include(p => p.Auteur).Include(p => p.Documents).Include(p => p.Cibles)
            .Where(p => p.Auteur!.EtablissementId == EtabId && (p.DateFin == null || p.DateFin.Value.Date >= today));

        if (!string.IsNullOrWhiteSpace(cibleType))
        {
            var ct = cibleType.Trim().ToUpperInvariant();
            if (ct == "CLASSE" && int.TryParse(cibleValeur, out var cid)) q = q.Where(p => p.Cibles.Any(x => x.TypeCible == TypeCible.CLASSE && x.ClasseId == cid));
            else if (ct == "MATIERE" && int.TryParse(cibleValeur, out var mid)) q = q.Where(p => p.Cibles.Any(x => x.TypeCible == TypeCible.MATIERE && x.MatiereId == mid));
            else if (ct == "PROFIL" && !string.IsNullOrWhiteSpace(cibleValeur)) q = q.Where(p => p.Cibles.Any(x => x.TypeCible == TypeCible.PROFIL && x.RoleId == cibleValeur));
        }

        var pubs = await q.OrderByDescending(p => p.DatePublication).ToListAsync();
        var classeNames = await _db.Classes.Where(c => c.Filiere!.EtablissementId == EtabId).ToDictionaryAsync(c => c.Id, c => c.Libelle);
        var matiereNames = await _db.Matieres.Where(m => m.EtablissementId == EtabId).ToDictionaryAsync(m => m.Id, m => m.Libelle);
        var items = pubs.Select(p => new AnnonceItemVm
        {
            Id = p.Id,
            Titre = p.Titre,
            Contenu = p.Description ?? "",
            Date = p.DatePublication,
            DateFin = p.DateFin,
            Auteur = (p.Auteur!.Prenom + " " + p.Auteur!.Nom).Trim(),
            EstAuteur = p.AuteurId == userId,
            Documents = p.Documents.Select(d => new AnnonceDocVm { Id = d.Id, Nom = d.NomFichier, Taille = d.Taille }).ToList(),
            Cibles = p.Cibles.Select(c => c.TypeCible switch {
                TypeCible.CLASSE => "Classe: " + (c.ClasseId.HasValue && classeNames.TryGetValue(c.ClasseId.Value, out var cn) ? cn : ("#" + c.ClasseId)),
                TypeCible.MATIERE => "Matière: " + (c.MatiereId.HasValue && matiereNames.TryGetValue(c.MatiereId.Value, out var mn) ? mn : ("#" + c.MatiereId)),
                TypeCible.PROFIL => "Profil: " + (c.RoleId ?? ""),
                _ => c.TypeCible.ToString()
            }).ToList()
        }).ToList();

        var etab = await _db.Etablissements.FirstOrDefaultAsync(e => e.Id == EtabId);
        var vm = new AdminAnnoncesVm
        {
            Annonces = items,
            Etablissement = etab == null ? null : new AdminEtablissementVm { Id = etab.Id, Nom = etab.Nom, Adresse = etab.Adresse, Telephone = etab.Telephone, Email = etab.Email },
            Classes = (await _db.Classes.Where(c => c.Filiere!.EtablissementId == EtabId).OrderBy(c => c.Libelle).ToListAsync()).Select(c => new OptionVm{ IntId=c.Id, Label=c.Libelle }).ToList(),
            Matieres = (await _db.Matieres.Where(m => m.EtablissementId == EtabId).OrderBy(m => m.Libelle).ToListAsync()).Select(m => new OptionVm{ IntId=m.Id, Label=m.Libelle }).ToList(),
            SuccessMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string,
            CibleFiltre = cibleType
        };
        ViewData["Title"] = "Annonces";
        ViewData["ActiveMenu"] = "babillard";
        return View(vm);
    }

    [HttpPost("/admin/annonces")]
    [Authorize(Policy="M5.Publication.Publier")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(30_000_000)]
    public async Task<IActionResult> PublierAnnonce(string titre, string? contenu, DateTime? dateFin,
        string? cibleProfil, List<int>? classeIds, List<int>? matiereIds, List<IFormFile>? fichiers, int? publicationId)
    {
        if (string.IsNullOrWhiteSpace(titre)) { TempData["Error"] = "Le titre est requis."; return RedirectToAction(nameof(Annonces)); }
        var userId = _users.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        if (dateFin.HasValue && dateFin.Value.Date < DateTime.Today)
        {
            TempData["Error"] = "La date de fin doit être supérieure ou égale à aujourd'hui.";
            return RedirectToAction(nameof(Annonces));
        }

        var allowedExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".png", ".jpg", ".jpeg" };
        const long maxFile = 10 * 1024 * 1024;
        fichiers ??= new();
        foreach (var f in fichiers.Where(f => f != null && f.Length > 0))
        {
            var ext = Path.GetExtension(f.FileName);
            if (!allowedExt.Contains(ext)) { TempData["Error"] = $"Type de fichier non autorisé: {f.FileName}"; return RedirectToAction(nameof(Annonces)); }
            if (f.Length > maxFile) { TempData["Error"] = $"Fichier trop volumineux (max 10 Mo): {f.FileName}"; return RedirectToAction(nameof(Annonces)); }
        }

        Publication pub;
        if (publicationId.HasValue)
        {
            var existing = await _db.Publications.Include(p => p.Documents).Include(p => p.Cibles).Include(p => p.Auteur)
                .FirstOrDefaultAsync(p => p.Id == publicationId.Value && p.Auteur!.EtablissementId == EtabId);
            if (existing == null) return NotFound();
            if (existing.AuteurId != userId) { TempData["Error"] = "Vous ne pouvez modifier que vos propres publications."; return RedirectToAction(nameof(Annonces)); }
            pub = existing;
            pub.Titre = titre.Trim();
            pub.Description = string.IsNullOrWhiteSpace(contenu) ? null : contenu.Trim();
            pub.DateFin = dateFin?.Date;
            pub.DateModification = DateTime.UtcNow;
            _db.CiblesDiffusion.RemoveRange(pub.Cibles);
            pub.Cibles.Clear();
            if (fichiers.Any(f => f.Length > 0))
            {
                var root = GetUploadRoot();
                Directory.CreateDirectory(root);
                foreach (var oldDoc in pub.Documents)
                {
                    var oldPath = Path.Combine(root, oldDoc.Chemin);
                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                }
                _db.Documents.RemoveRange(pub.Documents);
                pub.Documents.Clear();
            }
        }
        else
        {
            pub = new Publication
            {
                Titre = titre.Trim(),
                Description = string.IsNullOrWhiteSpace(contenu) ? null : contenu.Trim(),
                DatePublication = DateTime.UtcNow,
                DateFin = dateFin?.Date,
                AuteurId = userId
            };
            _db.Publications.Add(pub);
        }

        var addedAny = false;
        if (!string.IsNullOrWhiteSpace(cibleProfil))
        {
            foreach (var r in cibleProfil.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(r)) continue;
                pub.Cibles.Add(new CibleDiffusion { TypeCible = TypeCible.PROFIL, RoleId = r });
                addedAny = true;
            }
        }
        if (classeIds != null)
        {
            foreach (var cid in classeIds.Distinct())
            {
                var ok = await _db.Classes.AnyAsync(c => c.Id == cid && c.Filiere!.EtablissementId == EtabId);
                if (!ok) { TempData["Error"] = "Classe cible invalide."; return RedirectToAction(nameof(Annonces)); }
                pub.Cibles.Add(new CibleDiffusion { TypeCible = TypeCible.CLASSE, ClasseId = cid });
                addedAny = true;
            }
        }
        if (matiereIds != null)
        {
            foreach (var mid in matiereIds.Distinct())
            {
                var ok = await _db.Matieres.AnyAsync(m => m.Id == mid && m.EtablissementId == EtabId);
                if (!ok) { TempData["Error"] = "Matière cible invalide."; return RedirectToAction(nameof(Annonces)); }
                pub.Cibles.Add(new CibleDiffusion { TypeCible = TypeCible.MATIERE, MatiereId = mid });
                addedAny = true;
            }
        }
        if (!addedAny)
        {
            // Défaut: profils de l'établissement. Ciblage "Enseignement" non proposé (M1 non intégré).
            var roleNames = await _db.Roles.Select(r => r.Name).Where(n => n != null && n != "SuperAdministrateur").ToListAsync();
            foreach (var rn in roleNames.Distinct())
                pub.Cibles.Add(new CibleDiffusion { TypeCible = TypeCible.PROFIL, RoleId = rn });
        }

        var rootPath = GetUploadRoot();
        Directory.CreateDirectory(rootPath);
        foreach (var f in fichiers.Where(f => f != null && f.Length > 0))
        {
            var ext = Path.GetExtension(f.FileName);
            var stored = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            var full = Path.Combine(rootPath, stored);
            await using (var stream = System.IO.File.Create(full))
                await f.CopyToAsync(stream);
            pub.Documents.Add(new Document
            {
                NomFichier = Path.GetFileName(f.FileName),
                TypeMime = string.IsNullOrWhiteSpace(f.ContentType) ? "application/octet-stream" : f.ContentType,
                Taille = f.Length,
                Chemin = stored
            });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = publicationId.HasValue ? "Publication modifiée." : "Publication publiée.";
        return RedirectToAction(nameof(Annonces));
    }

    [HttpPost("/admin/annonces/{id:int}/supprimer")]
    [Authorize(Policy="M5.Publication.GererSiennes")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerAnnonce(int id)
    {
        var userId = _users.GetUserId(User);
        var pub = await _db.Publications.Include(p => p.Documents).FirstOrDefaultAsync(p => p.Id == id && p.Auteur!.EtablissementId == EtabId);
        if (pub == null) return NotFound();
        if (pub.AuteurId != userId) { TempData["Error"] = "Vous ne pouvez supprimer que vos propres publications."; return RedirectToAction(nameof(Annonces)); }
        var root = GetUploadRoot();
        foreach (var d in pub.Documents)
        {
            var path = Path.Combine(root, d.Chemin);
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }
        _db.Publications.Remove(pub);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Publication supprimée.";
        return RedirectToAction(nameof(Annonces));
    }

    [HttpGet("/admin/annonces/documents/{id:int}")]
    [Authorize(Policy="M5.Publication.Telecharger")]
    public async Task<IActionResult> TelechargerDocumentAnnonce(int id)
    {
        var doc = await _db.Documents.Include(d => d.Publication)!.ThenInclude(p => p!.Auteur)
            .FirstOrDefaultAsync(d => d.Id == id && d.Publication!.Auteur!.EtablissementId == EtabId);
        if (doc?.Publication == null) return NotFound();
        var root = GetUploadRoot();
        var full = Path.Combine(root, doc.Chemin);
        if (!System.IO.File.Exists(full)) return NotFound();
        return PhysicalFile(full, doc.TypeMime, doc.NomFichier);
    }

    private string GetUploadRoot()
    {
        var configured = _config["Storage:UploadsPath"];
        return string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(_env.ContentRootPath, "App_Data", "uploads")
            : Path.GetFullPath(configured);
    }
}
