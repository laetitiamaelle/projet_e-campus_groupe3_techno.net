using eCampus.Core.Entities.M0;

namespace eCampus.Core.Entities.M5;

public class Publication
{
    public int Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DatePublication { get; set; } = DateTime.UtcNow;
    public DateTime? DateFin { get; set; }
    public DateTime? DateModification { get; set; }

    public string AuteurId { get; set; } = null!;
    public Utilisateur? Auteur { get; set; }

    public ICollection<Document> Documents { get; set; } = new List<Document>();
    public ICollection<CibleDiffusion> Cibles { get; set; } = new List<CibleDiffusion>();
}
