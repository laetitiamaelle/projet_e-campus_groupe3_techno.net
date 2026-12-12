using eCampus.Web.Security;
using eCampus.Core.Entities.M0;
using eCampus.Core.Entities.M5;
using eCampus.Core.Enums;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Controllers;

[ApiController]
[Route("api/babillard")]
[Authorize]
public class BabillardController : ControllerBase
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".png", ".jpg", ".jpeg" };
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public BabillardController(AppDbContext db, IWebHostEnvironment env, IConfiguration config)
    {
        _db = db;
        _env = env;
        _config = config;
    }

    public record CibleRequest(string TypeCible, int? ClasseId, int? MatiereId, string? RoleId);

    [HttpPost("publications")]
    [Authorize(Policy = "M5.Publication.Publier")]
    [RequestSizeLimit(30_000_000)]
    public async Task<IActionResult> Publier([FromForm] string titre, [FromForm] string? description, [FromForm] string ciblesJson, [FromForm] List<IFormFile> fichiers)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var auteur = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (auteur is null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(titre))
            return BadRequest(new { success = false, message = "Le titre est requis." });
        if (fichiers is null || fichiers.Count == 0)
            return BadRequest(new { success = false, message = "Au moins un document est requis." });

        List<CibleRequest>? cibles;
        try { cibles = System.Text.Json.JsonSerializer.Deserialize<List<CibleRequest>>(ciblesJson, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch { return BadRequest(new { success = false, message = "ciblesJson invalide (JSON attendu)." }); }

        if (cibles is null || cibles.Count == 0)
            return BadRequest(new { success = false, message = "Au moins une cible est requise." });

        var etabId = User.GetEtablissementId();
        var validation = await ValidateCiblesAsync(cibles, etabId);
        if (validation is not null) return BadRequest(new { success = false, message = validation });

        // validate files
        foreach (var f in fichiers)
        {
            if (f.Length <= 0) return BadRequest(new { success = false, message = $"Fichier vide: {f.FileName}" });
            if (f.Length > MaxFileSizeBytes) return BadRequest(new { success = false, message = $"Fichier trop volumineux (max 10 Mo): {f.FileName}" });
            var ext = Path.GetExtension(f.FileName);
            if (!AllowedExtensions.Contains(ext)) return BadRequest(new { success = false, message = $"Type de fichier non autorise: {f.FileName}" });
        }

        var pub = new Publication
        {
            Titre = titre.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            AuteurId = auteur.Id,
            DatePublication = DateTime.UtcNow
        };

        foreach (var c in cibles)
        {
            pub.Cibles.Add(new CibleDiffusion
            {
                TypeCible = Enum.Parse<TypeCible>(c.TypeCible, true),
                ClasseId = c.ClasseId,
                MatiereId = c.MatiereId,
                RoleId = c.RoleId
            });
        }

        var root = GetStorageRoot();
        Directory.CreateDirectory(root);
        foreach (var f in fichiers)
        {
            var ext = Path.GetExtension(f.FileName);
            var storedName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            var fullPath = Path.Combine(root, storedName);
            await using (var stream = System.IO.File.Create(fullPath))
            {
                await f.CopyToAsync(stream);
            }

            pub.Documents.Add(new Document
            {
                NomFichier = Path.GetFileName(f.FileName),
                TypeMime = string.IsNullOrWhiteSpace(f.ContentType) ? "application/octet-stream" : f.ContentType,
                Taille = f.Length,
                Chemin = storedName // relative name only; never exposed as direct path
            });
        }

        _db.Publications.Add(pub);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Publication creee.",
            publication = new { pub.Id, pub.Titre, pub.Description, pub.DatePublication, documents = pub.Documents.Select(d => new { d.Id, d.NomFichier, d.Taille, d.TypeMime }), cibles = pub.Cibles.Select(c => new { typeCible = c.TypeCible.ToString(), c.ClasseId, c.MatiereId, c.RoleId }) }
        });
    }

    [HttpGet("publications")]
    [Authorize(Policy = "M5.Publication.Consulter")]
    public async Task<IActionResult> MesPublications()
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return Unauthorized();

        var roleNames = await (from ur in _db.UserRoles
                               join r in _db.Roles on ur.RoleId equals r.Id
                               where ur.UserId == userId
                               select r.Name).ToListAsync();

        // student classes (active inscriptions)
        var classeIds = await _db.Inscriptions
            .Where(i => i.EtudiantId == userId && i.Decision == DecisionInscription.EN_COURS)
            .Select(i => i.ClasseId)
            .Distinct()
            .ToListAsync();

        // For now ENSEIGNEMENT targeting is not linked to a module entity; ignore safely.
        var now = DateTime.UtcNow;
        var query = _db.Publications
            .AsNoTracking()
            .Where(p => p.DateFin == null || p.DateFin >= now)
            .Where(p =>
                p.AuteurId == userId || // auteur voit ses publications
                p.Cibles.Any(c =>
                    (c.TypeCible == TypeCible.PROFIL && c.RoleId != null && roleNames.Contains(c.RoleId)) ||
                    (c.TypeCible == TypeCible.CLASSE && c.ClasseId != null && classeIds.Contains(c.ClasseId.Value))
                ));

        // same establishment visibility: only publications whose author belongs to same etab (or mine)
        query = query.Where(p => p.Auteur!.EtablissementId == user.EtablissementId || p.AuteurId == userId);

        var items = await query
            .OrderByDescending(p => p.DatePublication)
            .Select(p => new
            {
                p.Id,
                p.Titre,
                p.Description,
                p.DatePublication,
                p.DateModification,
                auteur = new { p.Auteur!.Id, p.Auteur.Nom, p.Auteur.Prenom, p.Auteur.Email },
                documents = p.Documents.Select(d => new { d.Id, d.NomFichier, d.Taille, d.TypeMime }),
                cibles = p.Cibles.Select(c => new { typeCible = c.TypeCible.ToString(), c.ClasseId, c.MatiereId, c.RoleId }),
                estAuteur = p.AuteurId == userId
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("publications/{id:int}")]
    [Authorize(Policy = "M5.Publication.Consulter")]
    public async Task<IActionResult> GetPublication(int id)
    {
        var list = await MesPublicationsFilteredById(id);
        if (list is null) return NotFound();
        return Ok(list);
    }

    [HttpGet("documents/{documentId:int}/telecharger")]
    [Authorize(Policy = "M5.Publication.Telecharger")]
    public async Task<IActionResult> Telecharger(int documentId)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var doc = await _db.Documents.Include(d => d.Publication)!.ThenInclude(p => p!.Cibles)
            .Include(d => d.Publication)!.ThenInclude(p => p!.Auteur)
            .FirstOrDefaultAsync(d => d.Id == documentId);
        if (doc?.Publication is null) return NotFound();

        if (!await CanAccessPublicationAsync(doc.Publication, userId))
            return Forbid();

        var fullPath = Path.Combine(GetStorageRoot(), doc.Chemin);
        if (!System.IO.File.Exists(fullPath)) return NotFound(new { success = false, message = "Fichier introuvable." });

        return PhysicalFile(fullPath, doc.TypeMime, doc.NomFichier);
    }

    [HttpPut("publications/{id:int}")]
    [Authorize(Policy = "M5.Publication.GererSiennes")]
    [RequestSizeLimit(30_000_000)]
    public async Task<IActionResult> Modifier(int id, [FromForm] string titre, [FromForm] string? description, [FromForm] string ciblesJson, [FromForm] List<IFormFile>? fichiers)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var pub = await _db.Publications.Include(p => p.Documents).Include(p => p.Cibles)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (pub is null) return NotFound();
        if (pub.AuteurId != userId) return Forbid();

        if (string.IsNullOrWhiteSpace(titre)) return BadRequest(new { success = false, message = "Le titre est requis." });

        List<CibleRequest>? cibles;
        try { cibles = System.Text.Json.JsonSerializer.Deserialize<List<CibleRequest>>(ciblesJson, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch { return BadRequest(new { success = false, message = "ciblesJson invalide (JSON attendu)." }); }
        if (cibles is null || cibles.Count == 0) return BadRequest(new { success = false, message = "Au moins une cible est requise." });

        var validation = await ValidateCiblesAsync(cibles, User.GetEtablissementId());
        if (validation is not null) return BadRequest(new { success = false, message = validation });

        pub.Titre = titre.Trim();
        pub.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        pub.DateModification = DateTime.UtcNow;

        _db.CiblesDiffusion.RemoveRange(pub.Cibles);
        foreach (var c in cibles)
        {
            pub.Cibles.Add(new CibleDiffusion { PublicationId = pub.Id, TypeCible = Enum.Parse<TypeCible>(c.TypeCible, true), ClasseId = c.ClasseId, MatiereId = c.MatiereId, RoleId = c.RoleId });
        }

        if (fichiers is not null && fichiers.Count > 0)
        {
            foreach (var f in fichiers)
            {
                if (f.Length <= 0 || f.Length > MaxFileSizeBytes) return BadRequest(new { success = false, message = $"Fichier invalide: {f.FileName}" });
                var ext = Path.GetExtension(f.FileName);
                if (!AllowedExtensions.Contains(ext)) return BadRequest(new { success = false, message = $"Type de fichier non autorise: {f.FileName}" });
            }

            // replace docs
            var root = GetStorageRoot();
            Directory.CreateDirectory(root);
            foreach (var old in pub.Documents)
            {
                var oldPath = Path.Combine(root, old.Chemin);
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }
            _db.Documents.RemoveRange(pub.Documents);

            foreach (var f in fichiers)
            {
                var ext = Path.GetExtension(f.FileName);
                var storedName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
                var fullPath = Path.Combine(root, storedName);
                await using (var stream = System.IO.File.Create(fullPath))
                {
                    await f.CopyToAsync(stream);
                }
                pub.Documents.Add(new Document { NomFichier = Path.GetFileName(f.FileName), TypeMime = string.IsNullOrWhiteSpace(f.ContentType) ? "application/octet-stream" : f.ContentType, Taille = f.Length, Chemin = storedName });
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = "Publication modifiee." });
    }

    [HttpDelete("publications/{id:int}")]
    [Authorize(Policy = "M5.Publication.GererSiennes")]
    public async Task<IActionResult> Supprimer(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var pub = await _db.Publications.Include(p => p.Documents).FirstOrDefaultAsync(p => p.Id == id);
        if (pub is null) return NotFound();
        if (pub.AuteurId != userId) return Forbid();

        var root = GetStorageRoot();
        foreach (var d in pub.Documents)
        {
            var path = Path.Combine(root, d.Chemin);
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }

        _db.Publications.Remove(pub);
        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = "Publication supprimee." });
    }

    private string GetStorageRoot()
    {
        var configured = _config["Storage:UploadsPath"] ?? "storage/uploads";
        return Path.IsPathRooted(configured) ? configured : Path.Combine(_env.ContentRootPath, configured);
    }

    private async Task<string?> ValidateCiblesAsync(List<CibleRequest> cibles, int? etabId)
    {
        foreach (var c in cibles)
        {
            if (!Enum.TryParse<TypeCible>(c.TypeCible, true, out var type))
                return $"TypeCible invalide: {c.TypeCible}";

            switch (type)
            {
                case TypeCible.CLASSE:
                    if (!c.ClasseId.HasValue) return "ClasseId requis pour une cible CLASSE.";
                    var classeOk = await _db.Classes.AnyAsync(cl => cl.Id == c.ClasseId.Value && cl.AnneeAcademique!.EtablissementId == etabId);
                    if (!classeOk) return "Classe cible invalide pour votre etablissement.";
                    break;
                case TypeCible.MATIERE:
                    if (!c.MatiereId.HasValue) return "MatiereId requis pour une cible MATIERE.";
                    var matOk = await _db.Matieres.AnyAsync(m => m.Id == c.MatiereId.Value && m.EtablissementId == etabId);
                    if (!matOk) return "Matiere cible invalide pour votre etablissement.";
                    break;
                case TypeCible.PROFIL:
                    if (string.IsNullOrWhiteSpace(c.RoleId)) return "RoleId requis pour une cible PROFIL.";
                    var roleOk = await _db.Roles.AnyAsync(r => r.Id == c.RoleId || r.Name == c.RoleId);
                    if (!roleOk) return "Role cible invalide.";
                    // normalize role name to role id storage? keep as provided name/id
                    break;
                case TypeCible.ENSEIGNEMENT:
                    return "Ciblage ENSEIGNEMENT indisponible (module M1 non integre).";
            }
        }
        return null;
    }

    private async Task<bool> CanAccessPublicationAsync(Publication pub, string userId)
    {
        if (pub.AuteurId == userId) return true;

        var roleNames = await (from ur in _db.UserRoles
                               join r in _db.Roles on ur.RoleId equals r.Id
                               where ur.UserId == userId
                               select r.Name).ToListAsync();
        var roleIds = await _db.UserRoles.Where(ur => ur.UserId == userId).Select(ur => ur.RoleId).ToListAsync();
        var classeIds = await _db.Inscriptions.Where(i => i.EtudiantId == userId && i.Decision == DecisionInscription.EN_COURS)
            .Select(i => i.ClasseId).Distinct().ToListAsync();

        return pub.Cibles.Any(c =>
            (c.TypeCible == TypeCible.PROFIL && c.RoleId != null && (roleNames.Contains(c.RoleId) || roleIds.Contains(c.RoleId))) ||
            (c.TypeCible == TypeCible.CLASSE && c.ClasseId != null && classeIds.Contains(c.ClasseId.Value)) ||
            (c.TypeCible == TypeCible.MATIERE && c.MatiereId != null && false) // matiere targeting needs student-course link (not modeled) => no access by default
        );
    }

    private async Task<object?> MesPublicationsFilteredById(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return null;

        var roleNames = await (from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id where ur.UserId == userId select r.Name).ToListAsync();
        var roleIds = await _db.UserRoles.Where(ur => ur.UserId == userId).Select(ur => ur.RoleId).ToListAsync();
        var classeIds = await _db.Inscriptions.Where(i => i.EtudiantId == userId && i.Decision == DecisionInscription.EN_COURS).Select(i => i.ClasseId).Distinct().ToListAsync();

        return await _db.Publications.AsNoTracking()
            .Where(p => p.Id == id)
            .Where(p => p.AuteurId == userId || (p.Auteur!.EtablissementId == user.EtablissementId && p.Cibles.Any(c =>
                (c.TypeCible == TypeCible.PROFIL && c.RoleId != null && (roleNames.Contains(c.RoleId) || roleIds.Contains(c.RoleId))) ||
                (c.TypeCible == TypeCible.CLASSE && c.ClasseId != null && classeIds.Contains(c.ClasseId.Value))
            )))
            .Select(p => new
            {
                p.Id, p.Titre, p.Description, p.DatePublication, p.DateModification,
                auteur = new { p.Auteur!.Id, p.Auteur.Nom, p.Auteur.Prenom, p.Auteur.Email },
                documents = p.Documents.Select(d => new { d.Id, d.NomFichier, d.Taille, d.TypeMime }),
                cibles = p.Cibles.Select(c => new { typeCible = c.TypeCible.ToString(), c.ClasseId, c.MatiereId, c.RoleId }),
                estAuteur = p.AuteurId == userId
            }).FirstOrDefaultAsync();
    }
}
