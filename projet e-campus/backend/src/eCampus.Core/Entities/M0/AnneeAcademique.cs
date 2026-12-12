using eCampus.Core.Enums;

namespace eCampus.Core.Entities.M0;

public class AnneeAcademique
{
    public int Id { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public StatutAnnee Statut { get; set; } = StatutAnnee.CREEE;
    
    public int EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }
}
