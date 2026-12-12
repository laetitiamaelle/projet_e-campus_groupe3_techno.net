using eCampus.Web.Security;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/admin")]
[RequireEtablissement]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;

    public record UpdateEtablissementRequest(string Nom, string? Adresse, string? Telephone, string? Email);

    [HttpGet("mon-etablissement")]
    [Authorize(Policy = "M0.Etablissement.Modifier")]
    public async Task<IActionResult> MonEtablissement()
    {
        var etabId = User.GetEtablissementId();
        if (etabId is null) return Forbid();

        var etab = await _db.Etablissements
            .Where(e => e.Id == etabId.Value)
            .Select(e => new { e.Id, e.Nom, e.Adresse, e.Telephone, e.Email })
            .FirstOrDefaultAsync();

        return etab is null ? NotFound() : Ok(etab);
    }

    [HttpPut("mon-etablissement")]
    [Authorize(Policy = "M0.Etablissement.Modifier")]
    public async Task<IActionResult> ModifierMonEtablissement([FromBody] UpdateEtablissementRequest req)
    {
        var etabId = User.GetEtablissementId();
        if (etabId is null) return Forbid();
        var etab = await _db.Etablissements.FirstOrDefaultAsync(e => e.Id == etabId.Value);
        if (etab is null) return NotFound();

        if (string.IsNullOrWhiteSpace(req.Nom))
            return BadRequest(new { success = false, message = "Le nom est requis." });

        etab.Nom = req.Nom.Trim();
        etab.Adresse = string.IsNullOrWhiteSpace(req.Adresse) ? null : req.Adresse.Trim();
        etab.Telephone = string.IsNullOrWhiteSpace(req.Telephone) ? null : req.Telephone.Trim();
        etab.Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
        await _db.SaveChangesAsync();

        return Ok(new { success = true, message = "Etablissement mis a jour.", etablissement = new { etab.Id, etab.Nom, etab.Adresse, etab.Telephone, etab.Email } });
    }
}
