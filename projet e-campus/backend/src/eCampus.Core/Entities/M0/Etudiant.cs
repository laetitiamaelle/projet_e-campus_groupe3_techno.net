namespace eCampus.Core.Entities.M0;

/// <summary>Compte créé sans classe ; inscrit par année via Inscription (règle 9.6-4).</summary>
public class Etudiant : Utilisateur
{
    public string? Matricule { get; set; }

    public ICollection<Inscription> Inscriptions { get; set; } = new List<Inscription>();
    public ICollection<LienParental> LiensParentaux { get; set; } = new List<LienParental>();
    public ICollection<DesignationDelegue> DesignationsDelegue { get; set; } = new List<DesignationDelegue>();
}