using eCampus.Web.Security;
using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/admin/annees")]
[RequireEtablissement]
public class AnneesAcademiquesController : ControllerBase
{
    private readonly AppDbContext _db;
    public AnneesAcademiquesController(AppDbContext db) => _db = db;

    public record AnneeRequest(string Libelle, DateTime DateDebut, DateTime DateFin);

    [HttpGet]
    [Authorize(Policy = "M0.Annee.Consulter")]
    public async Task<IActionResult> List()
    {
        var etabId = User.GetEtablissementId();
        var items = await _db.AnneesAcademiques
            .Where(a => a.EtablissementId == etabId)
            .OrderByDescending(a => a.DateDebut)
            .Select(a => new { a.Id, a.Libelle, a.DateDebut, a.DateFin, statut = a.Statut.ToString() })
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Policy = "M0.Annee.Gerer")]
    public async Task<IActionResult> Create([FromBody] AnneeRequest req)
    {
        var etabId = User.GetEtablissementId(); if (etabId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Libelle)) return BadRequest(new { success = false, message = "Libelle requis." });
        if (req.DateFin <= req.DateDebut) return BadRequest(new { success = false, message = "La date de fin doit etre apres la date de debut." });

        var exists = await _db.AnneesAcademiques.AnyAsync(a => a.EtablissementId == etabId && a.Libelle == req.Libelle.Trim());
        if (exists) return BadRequest(new { success = false, message = "Cette annee existe deja." });

        var annee = new AnneeAcademique
        {
            Libelle = req.Libelle.Trim(),
            DateDebut = req.DateDebut,
            DateFin = req.DateFin,
            Statut = StatutAnnee.CREEE,
            EtablissementId = etabId.Value
        };
        _db.AnneesAcademiques.Add(annee);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = "Annee creee.", annee = new { annee.Id, annee.Libelle, annee.DateDebut, annee.DateFin, statut = annee.Statut.ToString() } });
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "M0.Annee.Gerer")]
    public async Task<IActionResult> Update(int id, [FromBody] AnneeRequest req)
    {
        var etabId = User.GetEtablissementId();
        var annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == id && a.EtablissementId == etabId);
        if (annee is null) return NotFound();
        if (annee.Statut == StatutAnnee.CLOTUREE) return BadRequest(new { success = false, message = "Une annee cloturee ne peut plus etre modifiee." });
        if (string.IsNullOrWhiteSpace(req.Libelle)) return BadRequest(new { success = false, message = "Libelle requis." });
        if (req.DateFin <= req.DateDebut) return BadRequest(new { success = false, message = "La date de fin doit etre apres la date de debut." });

        annee.Libelle = req.Libelle.Trim();
        annee.DateDebut = req.DateDebut;
        annee.DateFin = req.DateFin;
        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = "Annee modifiee." });
    }

    [HttpPost("{id:int}/ouvrir")]
    [Authorize(Policy = "M0.Annee.Gerer")]
    public async Task<IActionResult> Ouvrir(int id)
    {
        var etabId = User.GetEtablissementId();
        var annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == id && a.EtablissementId == etabId);
        if (annee is null) return NotFound();
        if (annee.Statut != StatutAnnee.CREEE) return BadRequest(new { success = false, message = "Seule une annee CREEE peut etre ouverte." });

        var dejaOuverte = await _db.AnneesAcademiques.AnyAsync(a => a.EtablissementId == etabId && a.Statut == StatutAnnee.OUVERTE);
        if (dejaOuverte) return BadRequest(new { success = false, message = "Une annee est deja ouverte pour cet etablissement." });

        annee.Statut = StatutAnnee.OUVERTE;
        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = "Annee ouverte." });
    }

    [HttpPost("{id:int}/cloturer")]
    [Authorize(Policy = "M0.Annee.Gerer")]
    public async Task<IActionResult> Cloturer(int id)
    {
        var etabId = User.GetEtablissementId();
        var annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == id && a.EtablissementId == etabId);
        if (annee is null) return NotFound();
        if (annee.Statut != StatutAnnee.OUVERTE) return BadRequest(new { success = false, message = "Seule une annee OUVERTE peut etre cloturee." });

        annee.Statut = StatutAnnee.CLOTUREE;
        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = "Annee cloturee." });
    }
}
