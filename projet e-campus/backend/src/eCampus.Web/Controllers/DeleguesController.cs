using eCampus.Web.Security;
using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/admin/delegues")]
[RequireEtablissement]
public class DeleguesController : ControllerBase
{
    private readonly AppDbContext _db;
    public DeleguesController(AppDbContext db) => _db = db;

    public record DesignationRequest(string EtudiantId, int ClasseId);

    [HttpGet]
    [Authorize(Policy = "M0.Delegue.Gerer")]
    public async Task<IActionResult> List([FromQuery] int? classeId, [FromQuery] bool actifSeulement = true)
    {
        var etabId = User.GetEtablissementId();
        var q = _db.DesignationsDelegue
            .Where(d => d.Classe!.AnneeAcademique!.EtablissementId == etabId);
        if (classeId.HasValue) q = q.Where(d => d.ClasseId == classeId.Value);
        if (actifSeulement) q = q.Where(d => d.DateFin == null);

        var list = await q.OrderByDescending(d => d.DateDebut)
            .Select(d => new
            {
                d.Id,
                d.DateDebut,
                d.DateFin,
                etudiant = new { d.Etudiant!.Id, d.Etudiant.Nom, d.Etudiant.Prenom, d.Etudiant.Email },
                classe = new { d.Classe!.Id, d.Classe.Libelle },
                designePar = new { d.DesignePar!.Id, d.DesignePar.Nom, d.DesignePar.Prenom, d.DesignePar.Email }
            }).ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    [Authorize(Policy = "M0.Delegue.Gerer")]
    public async Task<IActionResult> Designer([FromBody] DesignationRequest req)
    {
        var etabId = User.GetEtablissementId();
        var userId = User.GetUserId();
        if (etabId is null || string.IsNullOrWhiteSpace(userId)) return Forbid();

        var classe = await _db.Classes
            .Include(c => c.AnneeAcademique)
            .FirstOrDefaultAsync(c => c.Id == req.ClasseId && c.AnneeAcademique!.EtablissementId == etabId);
        if (classe is null) return BadRequest(new { success = false, message = "Classe introuvable dans votre etablissement." });
        if (classe.AnneeAcademique!.Statut != StatutAnnee.OUVERTE)
            return BadRequest(new { success = false, message = "La designation exige une annee academique OUVERTE." });

        var etudiant = await _db.Users.OfType<Etudiant>()
            .FirstOrDefaultAsync(e => e.Id == req.EtudiantId && e.EtablissementId == etabId);
        if (etudiant is null) return BadRequest(new { success = false, message = "Etudiant introuvable dans votre etablissement." });

        var inscrit = await _db.Inscriptions.AnyAsync(i => i.EtudiantId == req.EtudiantId && i.ClasseId == req.ClasseId && i.Decision == DecisionInscription.EN_COURS);
        if (!inscrit) return BadRequest(new { success = false, message = "L'etudiant doit etre inscrit (actif) dans cette classe." });

        var existing = await _db.DesignationsDelegue.AnyAsync(d => d.ClasseId == req.ClasseId && d.DateFin == null);
        if (existing) return BadRequest(new { success = false, message = "Cette classe a deja un delegue actif. Retirez-le d'abord." });

        var designeur = await _db.Users.OfType<ResponsablePedagogique>()
            .FirstOrDefaultAsync(r => r.Id == userId && r.EtablissementId == etabId);
        // Allow only RP as designeur entity; if missing but permission exists, reject cleanly.
        if (designeur is null)
            return BadRequest(new { success = false, message = "Seul un responsable pedagogique rattache a l'etablissement peut designer un delegue." });

        var designation = new DesignationDelegue
        {
            EtudiantId = etudiant.Id,
            ClasseId = classe.Id,
            DesigneParId = designeur.Id,
            DateDebut = DateTime.UtcNow
        };
        _db.DesignationsDelegue.Add(designation);
        await _db.SaveChangesAsync();

        return Ok(new { success = true, message = "Delegue designe.", designation = new { designation.Id, designation.EtudiantId, designation.ClasseId, designation.DateDebut } });
    }

    [HttpPost("{id:int}/retirer")]
    [Authorize(Policy = "M0.Delegue.Gerer")]
    public async Task<IActionResult> Retirer(int id)
    {
        var etabId = User.GetEtablissementId();
        var designation = await _db.DesignationsDelegue
            .Include(d => d.Classe)!.ThenInclude(c => c!.AnneeAcademique)
            .FirstOrDefaultAsync(d => d.Id == id && d.Classe!.AnneeAcademique!.EtablissementId == etabId);
        if (designation is null) return NotFound(new { success = false, message = "Designation introuvable." });
        if (designation.DateFin is not null) return BadRequest(new { success = false, message = "Ce delegue est deja retire." });

        designation.DateFin = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = "Delegue retire." });
    }
}
