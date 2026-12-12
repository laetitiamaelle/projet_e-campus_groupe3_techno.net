using eCampus.Core.Entities.M5;
using eCampus.Core.Enums;
using Microsoft.AspNetCore.Identity;

namespace eCampus.Core.Entities.M0;

/// <summary>
/// Compte commun a tous les acteurs. Le compte est cree par l'administration (import/liste ou unitaire),
/// puis active via email avant connexion.
/// </summary>
public abstract class Utilisateur : IdentityUser<string>
{
    protected Utilisateur()
    {
        Id = Guid.NewGuid().ToString();
        SecurityStamp = Guid.NewGuid().ToString();
    }

    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string? Telephone { get; set; }

    /// <summary>Seul un compte actif peut se connecter.</summary>
    public StatutCompte Statut { get; set; } = StatutCompte.EN_ATTENTE_ACTIVATION;

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public DateTime? DerniereConnexion { get; set; }

    public int EchecsConnexion { get; set; }

    /// <summary>*-0..1 : null pour le super-administrateur.</summary>
    public int? EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }

    /// <summary>Jeton d'activation envoye par email apres creation/import du compte.</summary>
    public string? JetonActivation { get; set; }
    public DateTime? DateExpirationJeton { get; set; }
    public bool DoitChangerMotDePasse { get; set; } = true;

    /// <summary>Publications dont il est auteur (M5).</summary>
    public ICollection<Publication> Publications { get; set; } = new List<Publication>();
}