namespace eCampus.Core.Entities.M0;

/// <summary>Enseigne (M1) ; peut cumuler ResponsablePedagogique ({overlapping}).</summary>
public class Enseignant : Utilisateur
{
    public string? Specialite { get; set; }
}
