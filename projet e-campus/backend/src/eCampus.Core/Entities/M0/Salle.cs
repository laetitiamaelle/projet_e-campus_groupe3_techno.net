namespace eCampus.Core.Entities.M0;

public class Salle
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Libelle { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Amphitheatre, Salle de cours, Salle informatique, Salle TP, Atelier, Conference
    public int Capacite { get; set; }
    public string? Batiment { get; set; }
    public string? Equipement { get; set; }

    public int EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }

    public int? AnneeAcademiqueId { get; set; }
    public AnneeAcademique? AnneeAcademique { get; set; }
}
