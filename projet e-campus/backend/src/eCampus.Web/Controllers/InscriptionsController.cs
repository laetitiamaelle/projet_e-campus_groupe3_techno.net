using eCampus.Web.Security;
using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/admin/inscriptions")]
[RequireEtablissement]
public class InscriptionsController : ControllerBase
{
    private readonly AppDbContext _db;
    public InscriptionsController(AppDbContext db) => _db = db;

    public record InscriptionRequest(string EtudiantId, int ClasseId);

    [HttpGet]
    [Authorize(Policy = "M0.Inscription.Gerer")]
    public async Task<IActionResult> List([FromQuery] int? anneeId, [FromQuery] int? classeId)
    {
        var etabId = User.GetEtablissementId();
        var q = _db.Inscriptions
            .Where(i => i.AnneeAcademique!.EtablissementId == etabId && i.Etudiant!.EtablissementId == etabId);
        if (anneeId.HasValue) q = q.Where(i => i.AnneeAcademiqueId == anneeId.Value);
        if (classeId.HasValue) q = q.Where(i => i.ClasseId == classeId.Value);

        var list = await q.OrderByDescending(i => i.DateInscription)
            .Select(i => new
            {
                i.Id,
                i.DateInscription,
                decision = i.Decision.ToString(),
                etudiant = new { i.Etudiant!.Id, i.Etudiant.Nom, i.Etudiant.Prenom, i.Etudiant.Email, i.Etudiant.Matricule },
                classe = new { i.Classe!.Id, i.Classe.Libelle },
                annee = new { i.AnneeAcademique!.Id, i.AnneeAcademique.Libelle, statut = i.AnneeAcademique.Statut.ToString() }
            }).ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    [Authorize(Policy = "M0.Inscription.Gerer")]
    public async Task<IActionResult> Inscrire([FromBody] InscriptionRequest req)
    {
        var etabId = User.GetEtablissementId(); if (etabId is null) return Forbid();

        var etudiant = await _db.Users.OfType<Etudiant>()
            .FirstOrDefaultAsync(e => e.Id == req.EtudiantId && e.EtablissementId == etabId);
        if (etudiant is null) return BadRequest(new { success = false, message = "Etudiant introuvable dans votre etablissement." });
        if (etudiant.Statut == StatutCompte.DESACTIVE) return BadRequest(new { success = false, message = "Compte etudiant desactive." });

        var classe = await _db.Classes
            .Include(c => c.AnneeAcademique)
            .FirstOrDefaultAsync(c => c.Id == req.ClasseId && c.AnneeAcademique!.EtablissementId == etabId);
        if (classe is null) return BadRequest(new { success = false, message = "Classe introuvable dans votre etablissement." });
        if (classe.AnneeAcademique!.Statut != StatutAnnee.OUVERTE)
            return BadRequest(new { success = false, message = "L'inscription exige une annee academique OUVERTE." });

        var already = await _db.Inscriptions.AnyAsync(i => i.EtudiantId == req.EtudiantId && i.AnneeAcademiqueId == classe.AnneeAcademiqueId && i.Decision == DecisionInscription.EN_COURS);
        if (already) return BadRequest(new { success = false, message = "Cet etudiant a deja une inscription active pour cette annee (regle 1 inscription/an)." });

        var inscription = new Inscription
        {
            EtudiantId = etudiant.Id,
            ClasseId = classe.Id,
            AnneeAcademiqueId = classe.AnneeAcademiqueId,
            DateInscription = DateTime.UtcNow,
            Decision = DecisionInscription.EN_COURS
        };
        _db.Inscriptions.Add(inscription);
        await _db.SaveChangesAsync();

        return Ok(new { success = true, message = "Etudiant inscrit.", inscription = new { inscription.Id, inscription.EtudiantId, inscription.ClasseId, inscription.AnneeAcademiqueId, decision = inscription.Decision.ToString() } });
    }
}
