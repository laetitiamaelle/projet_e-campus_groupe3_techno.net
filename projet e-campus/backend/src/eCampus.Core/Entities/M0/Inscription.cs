namespace eCampus.Core.Entities.M0;
using eCampus.Core.Enums;

public class Inscription
{
    public int Id { get; set; }
    public DateTime DateInscription { get; set; } = DateTime.UtcNow;
    public DecisionInscription Decision { get; set; } = DecisionInscription.EN_COURS;

    public string EtudiantId { get; set; } = null!;
    public Etudiant? Etudiant { get; set; }

    public int ClasseId { get; set; }
    public Classe? Classe { get; set; }

    public int AnneeAcademiqueId { get; set; }
    public AnneeAcademique? AnneeAcademique { get; set; }
}
