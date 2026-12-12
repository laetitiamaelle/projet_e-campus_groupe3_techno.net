namespace eCampus.Core.Entities.M0;

public class Classe
{
    public int Id { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public int? EffectifPrevu { get; set; }
    public int? SallePrincipaleId { get; set; }
    public Salle? SallePrincipale { get; set; }

    public int FiliereId { get; set; }
    public Filiere? Filiere { get; set; }

    public int NiveauId { get; set; }
    public Niveau? Niveau { get; set; }

    public int AnneeAcademiqueId { get; set; }
    public AnneeAcademique? AnneeAcademique { get; set; }
}
