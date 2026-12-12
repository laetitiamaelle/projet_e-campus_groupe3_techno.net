namespace eCampus.Core.Interfaces;

/// <summary>Contrôle d'accès par permissions, réutilisable par tous les modules (séquence P5).</summary>
public interface IPermissionService
{
    Task<bool> PossedeAsync(int utilisateurId, string codePermission);
    Task<IReadOnlyCollection<string>> CodesAsync(int utilisateurId);
}