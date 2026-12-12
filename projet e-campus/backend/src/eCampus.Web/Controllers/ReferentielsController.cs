using eCampus.Web.Security;
using eCampus.Core.Entities.M0;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/admin/referentiels")]
[RequireEtablissement]
public class ReferentielsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ReferentielsController(AppDbContext db) => _db = db;

    public record FiliereRequest(string Code, string Libelle);
    public record NiveauRequest(string Libelle, int Ordre);
    public record MatiereRequest(string Code, string Libelle, int Credits);
    public record SalleRequest(string Code, int Capacite);
    public record ClasseRequest(string Libelle, int FiliereId, int NiveauId, int AnneeAcademiqueId);

    // FILIERES
    [HttpGet("filieres")]
    [Authorize(Policy = "M0.Referentiel.Consulter")]
    public async Task<IActionResult> ListFilieres()
    {
        var etabId = User.GetEtablissementId();
        return Ok(await _db.Filieres.Where(f => f.EtablissementId == etabId)
            .OrderBy(f => f.Code).Select(f => new { f.Id, f.Code, f.Libelle }).ToListAsync());
    }

    [HttpPost("filieres")]
    [Authorize(Policy = "M0.Referentiel.Gerer")]
    public async Task<IActionResult> CreateFiliere([FromBody] FiliereRequest req)
    {
        var etabId = User.GetEtablissementId(); if (etabId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Libelle))
            return BadRequest(new { success = false, message = "Code et libelle requis." });
        if (await _db.Filieres.AnyAsync(f => f.EtablissementId == etabId && f.Code == req.Code.Trim()))
            return BadRequest(new { success = false, message = "Code filiere deja utilise." });

        var f = new Filiere { Code = req.Code.Trim(), Libelle = req.Libelle.Trim(), EtablissementId = etabId.Value };
        _db.Filieres.Add(f); await _db.SaveChangesAsync();
        return Ok(new { success = true, filiere = new { f.Id, f.Code, f.Libelle } });
    }

    // NIVEAUX
    [HttpGet("niveaux")]
    [Authorize(Policy = "M0.Referentiel.Consulter")]
    public async Task<IActionResult> ListNiveaux()
    {
        var etabId = User.GetEtablissementId();
        return Ok(await _db.Niveaux.Where(n => n.EtablissementId == etabId)
            .OrderBy(n => n.Ordre).Select(n => new { n.Id, n.Libelle, n.Ordre }).ToListAsync());
    }

    [HttpPost("niveaux")]
    [Authorize(Policy = "M0.Referentiel.Gerer")]
    public async Task<IActionResult> CreateNiveau([FromBody] NiveauRequest req)
    {
        var etabId = User.GetEtablissementId(); if (etabId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Libelle)) return BadRequest(new { success = false, message = "Libelle requis." });
        var n = new Niveau { Libelle = req.Libelle.Trim(), Ordre = req.Ordre, EtablissementId = etabId.Value };
        _db.Niveaux.Add(n); await _db.SaveChangesAsync();
        return Ok(new { success = true, niveau = new { n.Id, n.Libelle, n.Ordre } });
    }

    // MATIERES
    [HttpGet("matieres")]
    [Authorize(Policy = "M0.Referentiel.Consulter")]
    public async Task<IActionResult> ListMatieres()
    {
        var etabId = User.GetEtablissementId();
        return Ok(await _db.Matieres.Where(m => m.EtablissementId == etabId)
            .OrderBy(m => m.Code).Select(m => new { m.Id, m.Code, m.Libelle, m.Credits }).ToListAsync());
    }

    [HttpPost("matieres")]
    [Authorize(Policy = "M0.Referentiel.Gerer")]
    public async Task<IActionResult> CreateMatiere([FromBody] MatiereRequest req)
    {
        var etabId = User.GetEtablissementId(); if (etabId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Libelle))
            return BadRequest(new { success = false, message = "Code et libelle requis." });
        if (await _db.Matieres.AnyAsync(m => m.EtablissementId == etabId && m.Code == req.Code.Trim()))
            return BadRequest(new { success = false, message = "Code matiere deja utilise." });
        var m = new Matiere { Code = req.Code.Trim(), Libelle = req.Libelle.Trim(), Credits = req.Credits, EtablissementId = etabId.Value };
        _db.Matieres.Add(m); await _db.SaveChangesAsync();
        return Ok(new { success = true, matiere = new { m.Id, m.Code, m.Libelle, m.Credits } });
    }

    // SALLES
    [HttpGet("salles")]
    [Authorize(Policy = "M0.Referentiel.Consulter")]
    public async Task<IActionResult> ListSalles()
    {
        var etabId = User.GetEtablissementId();
        return Ok(await _db.Salles.Where(s => s.EtablissementId == etabId)
            .OrderBy(s => s.Code).Select(s => new { s.Id, s.Code, s.Capacite }).ToListAsync());
    }

    [HttpPost("salles")]
    [Authorize(Policy = "M0.Referentiel.Gerer")]
    public async Task<IActionResult> CreateSalle([FromBody] SalleRequest req)
    {
        var etabId = User.GetEtablissementId(); if (etabId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Code)) return BadRequest(new { success = false, message = "Code requis." });
        if (await _db.Salles.AnyAsync(s => s.EtablissementId == etabId && s.Code == req.Code.Trim()))
            return BadRequest(new { success = false, message = "Code salle deja utilise." });
        var s = new Salle { Code = req.Code.Trim(), Capacite = req.Capacite, EtablissementId = etabId.Value };
        _db.Salles.Add(s); await _db.SaveChangesAsync();
        return Ok(new { success = true, salle = new { s.Id, s.Code, s.Capacite } });
    }

    // CLASSES
    [HttpGet("classes")]
    [Authorize(Policy = "M0.Referentiel.Consulter")]
    public async Task<IActionResult> ListClasses([FromQuery] int? anneeId)
    {
        var etabId = User.GetEtablissementId();
        var q = _db.Classes
            .Where(c => c.Filiere!.EtablissementId == etabId && c.Niveau!.EtablissementId == etabId && c.AnneeAcademique!.EtablissementId == etabId);
        if (anneeId.HasValue) q = q.Where(c => c.AnneeAcademiqueId == anneeId.Value);
        var items = await q.OrderBy(c => c.Libelle)
            .Select(c => new {
                c.Id, c.Libelle,
                filiere = new { c.Filiere!.Id, c.Filiere.Code, c.Filiere.Libelle },
                niveau = new { c.Niveau!.Id, c.Niveau.Libelle, c.Niveau.Ordre },
                annee = new { c.AnneeAcademique!.Id, c.AnneeAcademique.Libelle, statut = c.AnneeAcademique.Statut.ToString() }
            }).ToListAsync();
        return Ok(items);
    }

    [HttpPost("classes")]
    [Authorize(Policy = "M0.Referentiel.Gerer")]
    public async Task<IActionResult> CreateClasse([FromBody] ClasseRequest req)
    {
        var etabId = User.GetEtablissementId(); if (etabId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Libelle)) return BadRequest(new { success = false, message = "Libelle requis." });

        var filiere = await _db.Filieres.FirstOrDefaultAsync(f => f.Id == req.FiliereId && f.EtablissementId == etabId);
        if (filiere is null) return BadRequest(new { success = false, message = "Filiere invalide pour cet etablissement." });
        var niveau = await _db.Niveaux.FirstOrDefaultAsync(n => n.Id == req.NiveauId && n.EtablissementId == etabId);
        if (niveau is null) return BadRequest(new { success = false, message = "Niveau invalide pour cet etablissement." });
        var annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == req.AnneeAcademiqueId && a.EtablissementId == etabId);
        if (annee is null) return BadRequest(new { success = false, message = "Annee invalide pour cet etablissement." });

        var exists = await _db.Classes.AnyAsync(c => c.AnneeAcademiqueId == req.AnneeAcademiqueId && c.FiliereId == req.FiliereId && c.NiveauId == req.NiveauId && c.Libelle == req.Libelle.Trim());
        if (exists) return BadRequest(new { success = false, message = "Cette classe existe deja pour cette annee/filiere/niveau." });

        var c = new Classe { Libelle = req.Libelle.Trim(), FiliereId = req.FiliereId, NiveauId = req.NiveauId, AnneeAcademiqueId = req.AnneeAcademiqueId };
        _db.Classes.Add(c); await _db.SaveChangesAsync();
        return Ok(new { success = true, classe = new { c.Id, c.Libelle, c.FiliereId, c.NiveauId, c.AnneeAcademiqueId } });
    }
}
