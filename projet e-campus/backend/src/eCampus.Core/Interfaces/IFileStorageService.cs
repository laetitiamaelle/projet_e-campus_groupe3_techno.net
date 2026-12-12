namespace eCampus.Core.Interfaces;

/// <summary>Stockage des fichiers téléversés du babillard (M5).</summary>
public interface IFileStorageService
{
    /// <summary>Enregistre le fichier et retourne le chemin relatif stocké en base.</summary>
    Task<string> EnregistrerAsync(string nomFichierOriginal, Stream contenu);
    Task<Stream?> OuvrirAsync(string cheminRelatif);
    Task SupprimerAsync(string cheminRelatif);
}