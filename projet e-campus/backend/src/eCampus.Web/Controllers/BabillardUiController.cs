using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using eCampus.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using eCampus.Core.Entities.M0;

namespace eCampus.Web.Controllers;

[Authorize(Policy = "M5.Publication.Consulter")]
public class BabillardUiController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<Utilisateur> _users;

    public BabillardUiController(AppDbContext db, UserManager<Utilisateur> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet("/babillard")]
    public async Task<IActionResult> Index(string? cibleType = null, string? cibleValeur = null)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        var roles = await _users.GetRolesAsync(user);
        var role = roles.FirstOrDefault();
        var isAdmin = roles.Contains("Administrateur") || roles.Contains("SuperAdministrateur");
        var etabId = user.EtablissementId;

        var classeIds = await _db.Inscriptions
            .Where(i => i.EtudiantId == user.Id && i.Decision == DecisionInscription.EN_COURS)
            .Select(i => i.ClasseId)
            .ToListAsync();

        var today = DateTime.UtcNow.Date;
        var q = _db.Publications
            .Include(p => p.Auteur)
            .Include(p => p.Documents)
            .Include(p => p.Cibles)
            .Where(p => p.DateFin == null || p.DateFin.Value.Date >= today);

        // Visibilité: auteur OU ciblé (profil/classe/matière) dans le même établissement
        q = q.Where(p => p.AuteurId == user.Id
            || (p.Auteur!.EtablissementId == etabId && (
                p.Cibles.Any(c => c.TypeCible == TypeCible.PROFIL && c.RoleId == role)
                || (classeIds.Count > 0 && p.Cibles.Any(c => c.TypeCible == TypeCible.CLASSE && c.ClasseId.HasValue && classeIds.Contains(c.ClasseId.Value)))
                || p.Cibles.Any(c => c.TypeCible == TypeCible.MATIERE) // matière: visible si ciblé matière (filtrage fin enseignement nécessite M1)
            )));

        // Filtre cible (UI)
        if (!string.IsNullOrWhiteSpace(cibleType))
        {
            var ct = cibleType.Trim().ToUpperInvariant();
            if (ct == "CLASSE" && int.TryParse(cibleValeur, out var cid)) q = q.Where(p => p.Cibles.Any(x => x.TypeCible == TypeCible.CLASSE && x.ClasseId == cid));
            else if (ct == "MATIERE" && int.TryParse(cibleValeur, out var mid)) q = q.Where(p => p.Cibles.Any(x => x.TypeCible == TypeCible.MATIERE && x.MatiereId == mid));
            else if (ct == "PROFIL" && !string.IsNullOrWhiteSpace(cibleValeur)) q = q.Where(p => p.Cibles.Any(x => x.TypeCible == TypeCible.PROFIL && x.RoleId == cibleValeur));
        }

        var pubs = await q.OrderByDescending(p => p.DatePublication).ToListAsync();

        var classeNames = await _db.Classes.Where(c => c.Filiere!.EtablissementId == etabId).ToDictionaryAsync(c => c.Id, c => c.Libelle);
        var matiereNames = await _db.Matieres.Where(m => m.EtablissementId == etabId).ToDictionaryAsync(m => m.Id, m => m.Libelle);

        ViewData["Title"] = "Babillard";
        ViewData["ActiveMenu"] = "babillard";
        ViewBag.CibleType = cibleType;
        ViewBag.CibleValeur = cibleValeur;
        ViewBag.Classes = classeNames.Select(kv => new { Id = kv.Key, Libelle = kv.Value }).OrderBy(x => x.Libelle).ToList();
        ViewBag.Matieres = matiereNames.Select(kv => new { Id = kv.Key, Libelle = kv.Value }).OrderBy(x => x.Libelle).ToList();
        ViewBag.ClasseNames = classeNames;
        ViewBag.MatiereNames = matiereNames;
        return View(pubs);
    }
}
