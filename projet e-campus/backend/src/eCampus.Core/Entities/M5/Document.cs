namespace eCampus.Core.Entities.M5;

public class Document
{
    public int Id { get; set; }
    public string NomFichier { get; set; } = string.Empty;
    public string TypeMime { get; set; } = string.Empty;
    public long Taille { get; set; }
    public string Chemin { get; set; } = string.Empty;

    public int PublicationId { get; set; }
    public Publication? Publication { get; set; }
}
