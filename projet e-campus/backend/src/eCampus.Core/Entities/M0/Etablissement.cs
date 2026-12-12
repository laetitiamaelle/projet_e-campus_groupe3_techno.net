using eCampus.Core.Enums;

namespace eCampus.Core.Entities.M0;

public class Etablissement
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? Adresse { get; set; }
    public string? Telephone { get; set; }
    public string? Email { get; set; }
    public bool EstActif { get; set; } = true; // compat
    public StatutEtablissement Statut { get; set; } = StatutEtablissement.ACTIF;
    public DateTime? DateSuspension { get; set; }
    public string? MotifSuspension { get; set; }
}
