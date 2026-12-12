using eCampus.Web.Security;
using eCampus.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/admin/comptes")]
[Authorize(Policy = "M0.Compte.Importer")]
[RequireEtablissement]
public class ComptesImportController : ControllerBase
{
    private readonly ImportComptesService _import;
    public ComptesImportController(ImportComptesService import) => _import = import;

    [HttpPost("import")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Import([FromForm] IFormFile fichier)
    {
        if (fichier is null || fichier.Length == 0)
            return BadRequest(new { success = false, message = "Fichier CSV requis." });

        var ext = Path.GetExtension(fichier.FileName);
        if (!string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Le fichier doit etre un CSV (.csv)." });

        var etabId = User.GetEtablissementId();
        if (etabId is null) return Forbid();

        var baseUrl = $"{Request.Scheme}://{Request.Host}/api/auth/activation"; // endpoint activation (etape 2.5)
        await using var stream = fichier.OpenReadStream();
        var result = await _import.ImporterAsync(stream, etabId.Value, baseUrl);

        return Ok(new
        {
            success = result.Erreurs == 0,
            crees = result.Crees,
            erreurs = result.Erreurs,
            details = result.Details
        });
    }
}
