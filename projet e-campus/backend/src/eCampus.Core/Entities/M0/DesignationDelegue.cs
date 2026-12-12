namespace eCampus.Core.Entities.M0;

public class DesignationDelegue
{
    public int Id { get; set; }
    public DateTime DateDebut { get; set; } = DateTime.UtcNow;
    public DateTime? DateFin { get; set; }

    public string EtudiantId { get; set; } = null!;
    public Etudiant? Etudiant { get; set; }

    public int ClasseId { get; set; }
    public Classe? Classe { get; set; }

    public string DesigneParId { get; set; } = null!;
    public ResponsablePedagogique? DesignePar { get; set; }
}
