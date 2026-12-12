namespace eCampus.Core.Entities.M0;

public class Niveau
{
    public int Id { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public int Ordre { get; set; }
    public string? Description { get; set; }
    public string? Cycle { get; set; } // Licence, Master, Doctorat, Formation continue

    public int EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }

    public int? AnneeAcademiqueId { get; set; }
    public AnneeAcademique? AnneeAcademique { get; set; }
}
