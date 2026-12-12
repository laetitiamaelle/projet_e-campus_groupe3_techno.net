namespace eCampus.Core.Entities.M0;

public class Matiere
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Libelle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int VolumeHoraire { get; set; }
    public string? Description { get; set; }

    public int EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }

    public int? AnneeAcademiqueId { get; set; }
    public AnneeAcademique? AnneeAcademique { get; set; }
}
