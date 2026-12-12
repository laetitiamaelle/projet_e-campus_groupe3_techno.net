using System.Net;
using System.Net.Mail;
using System.Text;
using eCampus.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace eCampus.Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task EnvoyerAsync(string destinataire, string sujet, string corpsHtml)
    {
        var host = (_config["EmailSettings:SmtpHost"] ?? "").Trim();
        var port = int.TryParse(_config["EmailSettings:SmtpPort"], out var p) ? p : 587;
        var username = (_config["EmailSettings:Username"] ?? "").Trim();
        var password = (_config["EmailSettings:Password"] ?? "").Trim().Replace(" ", "");
        var from = (_config["EmailSettings:FromAddress"] ?? "").Trim();
        if (string.IsNullOrWhiteSpace(from))
            from = !string.IsNullOrWhiteSpace(username) ? username : "noreply@ecampus.local";
        if (!IsValidEmail(from) && IsValidEmail(username))
            from = username;
        if (!IsValidEmail(from))
            throw new InvalidOperationException($"EmailSettings:FromAddress invalide: '{from}'.");
        var fromName = (_config["EmailSettings:FromName"] ?? "e-Campus").Trim();
        var enableSsl = bool.TryParse(_config["EmailSettings:EnableSsl"], out var ssl) ? ssl : true;
        var pickupDir = _config["EmailSettings:PickupDirectory"];
        var usePickupFallback = bool.TryParse(_config["EmailSettings:UsePickupFallback"], out var pickup) && pickup;

        var to = (destinataire ?? "").Trim();
        if (!IsValidEmail(to))
            throw new InvalidOperationException($"Adresse email destinataire invalide: '{destinataire}'.");

        using var message = new MailMessage
        {
            From = new MailAddress(from, fromName),
            Subject = sujet,
            Body = corpsHtml,
            IsBodyHtml = true,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8
        };
        message.To.Add(to);

        if (!string.IsNullOrWhiteSpace(host))
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Configuration SMTP incomplète: Username/Password requis.");

            using var client = new SmtpClient(host, port)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                EnableSsl = enableSsl,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password),
                Timeout = 20000
            };

            // Important: ne pas basculer en pickup si SMTP est configuré.
            // Sinon l'application peut croire que l'email est parti alors qu'il n'a pas été réellement envoyé.
            try
            {
                await client.SendMailAsync(message);
                _logger.LogInformation("Email envoyé à {Destinataire} via SMTP {Host}:{Port}", destinataire, host, port);
                return;
            }
            catch (SmtpException ex)
            {
                var inner = ex.InnerException?.Message;
                var detail = string.IsNullOrWhiteSpace(inner) ? ex.Message : $"{ex.Message} | {inner}";
                throw new InvalidOperationException(
                    $"Échec SMTP {host}:{port} (SSL={enableSsl}, From={from}, User={username}, Status={ex.StatusCode}). " +
                    "Pour Gmail: utilisez un mot de passe d'application (16 caractères, 2FA activée), FromAddress=Username=adresse Gmail, port 587 avec EnableSsl=true. " +
                    $"Détail: {detail}", ex);
            }
            catch (Exception ex)
            {
                var inner = ex.InnerException?.Message;
                var detail = string.IsNullOrWhiteSpace(inner) ? ex.Message : $"{ex.Message} | {inner}";
                throw new InvalidOperationException(
                    $"Échec envoi email via SMTP {host}:{port} (From={from}, User={username}). Détail: {detail}", ex);
            }
        }

        // Mode dev explicite uniquement
        if (usePickupFallback && !string.IsNullOrWhiteSpace(pickupDir))
        {
            var full = Path.GetFullPath(pickupDir);
            Directory.CreateDirectory(full);
            var fileName = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}.eml";
            var path = Path.Combine(full, fileName);
            var eml = $"From: {fromName} <{from}>\r\nTo: {destinataire}\r\nSubject: {sujet}\r\nDate: {DateTime.UtcNow:R}\r\nMIME-Version: 1.0\r\nContent-Type: text/html; charset=utf-8\r\n\r\n{corpsHtml}";
            await File.WriteAllTextAsync(path, eml, Encoding.UTF8);
            _logger.LogWarning("SMTP non configuré. Email sauvegardé localement (pickup) pour {Destinataire} : {Path}", destinataire, path);
            return;
        }

        throw new InvalidOperationException(
            "Envoi email impossible: SMTP non configuré. Renseignez EmailSettings:SmtpHost/Port/Username/Password/FromAddress dans appsettings.json (ou activez UsePickupFallback=true uniquement pour le dev local).");
    }

    private static bool IsValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        try
        {
            _ = new MailAddress(value.Trim());
            return value.Contains('@');
        }
        catch
        {
            return false;
        }
    }
}
