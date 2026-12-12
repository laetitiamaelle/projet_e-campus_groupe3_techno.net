namespace eCampus.Core.Interfaces;

/// <summary>Notifications et invitations par email (séquences P2 et P3).</summary>
public interface IEmailService
{
    Task EnvoyerAsync(string destinataire, string sujet, string corpsHtml);
}