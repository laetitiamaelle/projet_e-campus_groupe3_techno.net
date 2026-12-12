using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using eCampus.Core.Entities.M0;
using eCampus.Core.Enums;
using eCampus.Core.Interfaces;
using eCampus.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace eCampus.Web.Services;

public record ImportCompteRow(
    int Ligne,
    string Nom,
    string Prenom,
    string Email,
    string? Telephone,
    string Role,
    string? Matricule,
    string? Classe,
    string? ParentNom,
    string? ParentEmail,
    string? ParentTelephone,
    string? ParentTypeLien);

public record ImportComptesResult(int Crees, int Erreurs, List<string> Details);

public class ImportComptesService
{
    private static readonly HashSet<string> RolesAutorises = new(StringComparer.OrdinalIgnoreCase)
        { "Etudiant", "Enseignant", "ResponsablePedagogique" };

    private readonly AppDbContext _db;
    private readonly UserManager<Utilisateur> _users;
    private readonly IEmailService _email;

    public ImportComptesService(AppDbContext db, UserManager<Utilisateur> users, IEmailService email)
    {
        _db = db;
        _users = users;
        _email = email;
    }

    public async Task<ImportComptesResult> ImporterAsync(Stream csvStream, int etablissementId, string baseActivationUrl, string? roleCible = null, int? anneeAcademiqueId = null)
    {
        var details = new List<string>();
        var crees = 0;
        var erreurs = 0;

        if (!string.IsNullOrWhiteSpace(roleCible) && !RolesAutorises.Contains(roleCible))
            return new ImportComptesResult(0, 1, [$"Rôle cible invalide: {roleCible}."]);

        AnneeAcademique? annee = null;
        if (anneeAcademiqueId.HasValue)
        {
            annee = await _db.AnneesAcademiques.FirstOrDefaultAsync(a => a.Id == anneeAcademiqueId.Value && a.EtablissementId == etablissementId);
            if (annee == null) return new ImportComptesResult(0, 1, ["Année académique cible introuvable."]);
        }

        if (string.Equals(roleCible, "Etudiant", StringComparison.OrdinalIgnoreCase))
        {
            if (annee == null) return new ImportComptesResult(0, 1, ["Veuillez sélectionner une année académique pour l'import des étudiants."]);
            if (annee.Statut != StatutAnnee.OUVERTE) return new ImportComptesResult(0, 1, ["L'année académique cible doit être ouverte pour importer des étudiants."]);
        }

        using var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var headerLine = await reader.ReadLineAsync();
        if (headerLine is null)
            return new ImportComptesResult(0, 1, ["Fichier CSV vide."]);

        var delimiter = DetectDelimiter(headerLine);
        var headers = ParseCsvLine(headerLine, delimiter).Select(NormalizeHeader).ToList();
        int Col(params string[] names)
        {
            foreach (var name in names)
            {
                var n = NormalizeHeader(name);
                var idx = headers.FindIndex(h => h == n);
                if (idx >= 0) return idx;
            }
            return -1;
        }

        var required = new[] { "nom", "prenom", "email" };
        foreach (var r in required)
        {
            if (Col(r) < 0)
                return new ImportComptesResult(0, 1, [$"Colonne obligatoire manquante: {r}. En-têtes acceptés (sans accent/espaces): nom, prenom, email."]);
        }
        if (string.IsNullOrWhiteSpace(roleCible) && Col("role") < 0)
            return new ImportComptesResult(0, 1, ["Colonne obligatoire manquante: role (ou sélectionnez un rôle cible)."]);
        var iNom = Col("nom");
        var iPrenom = Col("prenom");
        var iEmail = Col("email", "courriel");
        var iTel = Col("telephone", "tel", "phone");
        var iRole = Col("role");
        var iMatricule = Col("matricule");
        var iClasse = Col("classe", "classecode", "codeclasse");
        var iPNom = Col("parentnom", "nomparent");
        var iPEmail = Col("parentemail", "emailparent", "courrielparent");
        var iPTel = Col("parenttelephone", "telephoneparent", "telparent", "parenttel");
        var iPLien = Col("parenttypelien", "typelien", "lienparent", "parenttype", "typelienparent");
        string? Get(List<string> cols, int idx) => idx >= 0 && idx < cols.Count ? cols[idx].Trim() : null;

        var ligneNo = 1;
        string? line;
        while ((line = await reader.ReadLineAsync()) is not null)
        {
            ligneNo++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = ParseCsvLine(line, delimiter);

            var role = !string.IsNullOrWhiteSpace(roleCible) ? roleCible! : (Get(cols, iRole) ?? "");
            var row = new ImportCompteRow(
                ligneNo,
                Get(cols, iNom) ?? "",
                Get(cols, iPrenom) ?? "",
                Get(cols, iEmail) ?? "",
                Get(cols, iTel),
                role,
                Get(cols, iMatricule),
                Get(cols, iClasse),
                Get(cols, iPNom),
                Get(cols, iPEmail),
                Get(cols, iPTel),
                Get(cols, iPLien));

            var (ok, message) = await ImporterLigneAsync(row, etablissementId, baseActivationUrl, annee);
            if (ok) { crees++; details.Add($"Ligne {ligneNo}: OK - {row.Email}"); }
            else { erreurs++; details.Add($"Ligne {ligneNo}: ERREUR - {message}"); }
        }

        return new ImportComptesResult(crees, erreurs, details);
    }

    private async Task<(bool ok, string message)> ImporterLigneAsync(ImportCompteRow row, int etablissementId, string baseActivationUrl, AnneeAcademique? anneeCible)
    {
        if (string.IsNullOrWhiteSpace(row.Nom) || string.IsNullOrWhiteSpace(row.Prenom) ||
            string.IsNullOrWhiteSpace(row.Email) || string.IsNullOrWhiteSpace(row.Role))
            return (false, "nom, prenom, email et role sont obligatoires.");

        if (!IsValidEmail(row.Email)) return (false, "email invalide.");
        if (!RolesAutorises.Contains(row.Role)) return (false, $"role non autorise pour import ({row.Role}). Autorises: {string.Join(", ", RolesAutorises)}");

        var existing = await _users.FindByEmailAsync(row.Email.Trim());
        if (existing is not null) return (false, "un compte existe deja pour cet email.");

        Classe? classe = null;
        if (row.Role.Equals("Etudiant", StringComparison.OrdinalIgnoreCase))
        {
            if (anneeCible == null) return (false, "annee academique cible requise pour les etudiants.");
            if (string.IsNullOrWhiteSpace(row.Classe)) return (false, "classe obligatoire pour un etudiant.");
            classe = await _db.Classes.Include(c => c.AnneeAcademique)
                .FirstOrDefaultAsync(c => c.Filiere!.EtablissementId == etablissementId
                    && c.AnneeAcademiqueId == anneeCible.Id
                    && c.Libelle.ToLower() == row.Classe.Trim().ToLower());
            if (classe == null)
                return (false, $"classe '{row.Classe}' introuvable dans l'année {anneeCible.Libelle}.");

            if (string.IsNullOrWhiteSpace(row.ParentNom) || string.IsNullOrWhiteSpace(row.ParentEmail) || string.IsNullOrWhiteSpace(row.ParentTelephone))
                return (false, "parentNom, parentEmail et parentTelephone sont obligatoires pour un etudiant.");
            if (!IsValidEmail(row.ParentEmail!)) return (false, "email parent invalide.");
        }

        Utilisateur user = row.Role.ToLowerInvariant() switch
        {
            "etudiant" => new Etudiant { Matricule = null }, // matricule attribué à la 1re inscription
            "enseignant" => new Enseignant(),
            "responsablepedagogique" => new ResponsablePedagogique(),
            _ => throw new InvalidOperationException("Role invalide.")
        };

        var token = GenerateToken();
        user.Nom = row.Nom.Trim();
        user.Prenom = row.Prenom.Trim();
        user.Email = row.Email.Trim();
        user.UserName = row.Email.Trim();
        user.PhoneNumber = NullIfEmpty(row.Telephone);
        user.Telephone = NullIfEmpty(row.Telephone);
        user.EtablissementId = etablissementId;
        user.Statut = StatutCompte.EN_ATTENTE_ACTIVATION;
        user.DoitChangerMotDePasse = true;
        user.EmailConfirmed = false;
        user.JetonActivation = token;
        user.DateExpirationJeton = DateTime.UtcNow.AddDays(7);

        // Mot de passe provisoire aléatoire jamais communiqué (le mot de passe sera choisi à l'activation).
        var tempPassword = GenerateRandomSecret();
        var create = await _users.CreateAsync(user, tempPassword);
        if (!create.Succeeded)
            return (false, string.Join("; ", create.Errors.Select(e => e.Description)));

        var roleResult = await _users.AddToRoleAsync(user, NormalizeRoleName(row.Role));
        if (!roleResult.Succeeded)
        {
            await _users.DeleteAsync(user);
            return (false, "role non assigne: " + string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }

        var activationLink = BuildActivationLink(baseActivationUrl, user.Email!, token);

        if (user is Etudiant etudiant && classe != null && anneeCible != null)
        {
            // 1re inscription => attribution matricule immuable
            etudiant.Matricule = await GenererMatriculeAsync(etablissementId, DateTime.UtcNow);

            _db.Inscriptions.Add(new Inscription
            {
                EtudiantId = etudiant.Id,
                ClasseId = classe.Id,
                AnneeAcademiqueId = anneeCible.Id,
                DateInscription = DateTime.UtcNow,
                Decision = DecisionInscription.EN_COURS
            });

            var lien = new LienParental
            {
                EtudiantId = etudiant.Id,
                NomParent = row.ParentNom!.Trim(),
                EmailParent = row.ParentEmail!.Trim(),
                TelephoneParent = NullIfEmpty(row.ParentTelephone),
                TypeLien = ParseTypeLien(row.ParentTypeLien),
                Statut = StatutLien.INVITE,
                Jeton = GenerateToken(),
                DateExpiration = DateTime.UtcNow.AddDays(7)
            };
            _db.LiensParentaux.Add(lien);
            await _db.SaveChangesAsync();

            var parentLink = BuildParentActivationLink(baseActivationUrl, lien.EmailParent, lien.Jeton!);
            var parentBody = $@"
                <p>Bonjour <strong>{System.Net.WebUtility.HtmlEncode(lien.NomParent)}</strong>,</p>
                <p>Un compte e-Campus a été créé pour votre enfant <strong>{System.Net.WebUtility.HtmlEncode(user.Prenom)} {System.Net.WebUtility.HtmlEncode(user.Nom)}</strong>.</p>
                {EmailTemplates.InfoBox($"<div><span style='color:#64748b;'>Matricule :</span> <strong>{System.Net.WebUtility.HtmlEncode(etudiant.Matricule ?? "-")}</strong></div>")}
                <p>Pour confirmer votre lien parental et accéder au suivi, cliquez sur le bouton ci-dessous (lien valable 7 jours).</p>
                <p style='margin:20px 0;'>{EmailTemplates.Button("Confirmer mon lien parental", parentLink)}</p>
                <p style='color:#64748b;font-size:13px;'>Si le bouton ne fonctionne pas, copiez ce lien :<br/><span style='word-break:break-all;'>{System.Net.WebUtility.HtmlEncode(parentLink)}</span></p>";
            await TrySendEmailAsync(lien.EmailParent,
                "Invitation e-Campus - lien parental",
                EmailTemplates.Wrap("Invitation e-Campus", "Confirmez votre lien parental.", parentBody));
        }
        else
        {
            await _db.SaveChangesAsync();
        }

        var roleLabel = NormalizeRoleName(row.Role);
        var body = $@"
            <p>Bonjour <strong>{System.Net.WebUtility.HtmlEncode(user.Prenom)} {System.Net.WebUtility.HtmlEncode(user.Nom)}</strong>,</p>
            <p>Un compte e-Campus ({System.Net.WebUtility.HtmlEncode(roleLabel)}) a été créé pour vous par l'administration de votre établissement.</p>
            <p>Pour activer votre compte, choisissez votre mot de passe en cliquant sur le bouton ci-dessous. Ce lien est valable <strong>7 jours</strong>.</p>
            <p style='margin:20px 0;'>{EmailTemplates.Button("Activer mon compte", activationLink)}</p>
            <p style='color:#64748b;font-size:13px;'>Si le bouton ne fonctionne pas, copiez ce lien :<br/><span style='word-break:break-all;'>{System.Net.WebUtility.HtmlEncode(activationLink)}</span></p>
            <p style='color:#64748b;font-size:13px;'>Pour des raisons de sécurité, aucun mot de passe n'est envoyé par email.</p>";

        var mailSent = await TrySendEmailAsync(user.Email!,
            "Activez votre compte e-Campus",
            EmailTemplates.Wrap(
                "Activation de votre compte e-Campus",
                "Activez votre compte et choisissez votre mot de passe.",
                body));

        if (!mailSent)
            return (false, "compte créé (en attente d'activation) mais l'email d'activation n'a pas pu être envoyé.");

        return (true, "créé (en attente d'activation) + email d'activation envoyé");
    }

    public static string BuildActivationLink(string baseActivationUrl, string email, string token)
    {
        var baseUri = baseActivationUrl.Replace("/api/auth/activation", "/Account/Activation", StringComparison.OrdinalIgnoreCase);
        return $"{baseUri}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }

    public static string BuildParentActivationLink(string baseActivationUrl, string email, string token)
    {
        var baseUri = baseActivationUrl.Replace("/api/auth/activation", "/Account/ActivationParent", StringComparison.OrdinalIgnoreCase);
        return $"{baseUri}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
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

    private async Task<bool> TrySendEmailAsync(string to, string subject, string html)
    {
        try
        {
            await _email.EnvoyerAsync(to, subject, html);
            return true;
        }
        catch
        {
            // L'import ne doit pas échouer si SMTP est indisponible, mais le rapport doit l'indiquer.
            return false;
        }
    }

    private static string NormalizeRoleName(string role) => role.Trim().ToLowerInvariant() switch
    {
        "etudiant" => "Etudiant",
        "enseignant" => "Enseignant",
        "responsablepedagogique" => "ResponsablePedagogique",
        _ => role.Trim()
    };

    private static TypeLien ParseTypeLien(string? value) => (value ?? "").Trim().ToLowerInvariant() switch
    {
        "pere" => TypeLien.PERE,
        "mere" => TypeLien.MERE,
        "tuteur" => TypeLien.TUTEUR,
        _ => TypeLien.TUTEUR
    };

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsValidEmail(string email)
    {
        try { _ = new System.Net.Mail.MailAddress(email.Trim()); return true; }
        catch { return false; }
    }

    private static string GenerateToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    private static string GenerateRandomSecret()
    {
        // Secret interne jamais communiqué; l'utilisateur définira son mot de passe via le lien d'activation.
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)) + "aA1!";
    }

    internal static List<string> ParseCsvLine_ForTest(string line) => ParseCsvLine(line);
    internal static List<string> ParseCsvLine_ForTest(string line, char delimiter) => ParseCsvLine(line, delimiter);
    internal static string NormalizeHeader_ForTest(string header) => NormalizeHeader(header);
    internal static bool IsValidEmail_ForTest(string email) => IsValidEmail(email);
    internal static bool IsRoleAutorise_ForTest(string role) => RolesAutorises.Contains(role);

    private static char DetectDelimiter(string headerLine)
    {
        var candidates = new[] { ',', ';', '\t' };
        char best = ',';
        int bestCount = -1;
        foreach (var cand in candidates)
        {
            int count = 0;
            bool inQuotes = false;
            foreach (var c in headerLine)
            {
                if (c == '"') inQuotes = !inQuotes;
                else if (!inQuotes && c == cand) count++;
            }
            if (count > bestCount) { bestCount = count; best = cand; }
        }
        return bestCount > 0 ? best : ',';
    }

    private static string NormalizeHeader(string? header)
    {
        if (string.IsNullOrWhiteSpace(header)) return string.Empty;
        var trimmed = header.Trim().TrimStart('\uFEFF').ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(trimmed.Length);
        foreach (var ch in trimmed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(ch)) sb.Append(ch); // ignore espaces, underscores, ponctuation
        }
        return sb.ToString();
    }

    private static List<string> ParseCsvLine(string line, char delimiter = ',')
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else inQuotes = !inQuotes;
            }
            else if (c == delimiter && !inQuotes) { result.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        result.Add(sb.ToString());
        return result;
    }
}
