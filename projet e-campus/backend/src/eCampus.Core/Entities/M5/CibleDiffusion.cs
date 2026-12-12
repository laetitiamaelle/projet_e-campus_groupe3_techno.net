namespace eCampus.Core.Entities.M5;

using eCampus.Core.Enums;

public class CibleDiffusion
{
    public int Id { get; set; }
    public TypeCible TypeCible { get; set; }

    // FK conditionnelles selon le TypeCible
    public int? ClasseId { get; set; }
    public int? MatiereId { get; set; }
    public string? RoleId { get; set; }
    // public int? EnseignementId { get; set; } // A activer quand le module M1 sera integre

    public int PublicationId { get; set; }
    public Publication? Publication { get; set; }
}
