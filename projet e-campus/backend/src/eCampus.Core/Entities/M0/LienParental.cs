namespace eCampus.Core.Entities.M0;
using eCampus.Core.Enums;

public class LienParental
{
    public int Id { get; set; }
    public string NomParent { get; set; } = string.Empty;
    public string EmailParent { get; set; } = string.Empty;
    public string? TelephoneParent { get; set; }
    public TypeLien TypeLien { get; set; }
    public StatutLien Statut { get; set; } = StatutLien.INVITE;
    public string? Jeton { get; set; }
    public DateTime? DateExpiration { get; set; }

    public string EtudiantId { get; set; } = null!;
    public Etudiant? Etudiant { get; set; }

    public string? ParentId { get; set; }
    public Parent? Parent { get; set; }
}
