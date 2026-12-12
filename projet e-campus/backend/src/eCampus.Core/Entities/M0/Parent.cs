namespace eCampus.Core.Entities.M0;

/// <summary>Arrive uniquement par invitation email ; suit un ou plusieurs étudiants (règle 9.6-5).</summary>
public class Parent : Utilisateur
{
    public ICollection<LienParental> LiensParentaux { get; set; } = new List<LienParental>();
}