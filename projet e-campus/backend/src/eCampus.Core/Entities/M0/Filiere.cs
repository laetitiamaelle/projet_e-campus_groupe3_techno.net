namespace eCampus.Core.Entities.M0;

public class Filiere
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Libelle { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? DureeAnnees { get; set; }
    public string? ResponsableId { get; set; }
    public ResponsablePedagogique? Responsable { get; set; }

    public int EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }

    public int? AnneeAcademiqueId { get; set; }
    public AnneeAcademique? AnneeAcademique { get; set; }
}
