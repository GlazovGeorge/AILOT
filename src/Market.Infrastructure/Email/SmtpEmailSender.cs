using System.Net;
using System.Net.Mail;
using Market.Application;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Email;

/// <summary>
/// SMTP на встроенном клиенте платформы (<see cref="SmtpClient"/>) — отправка простого HTML-письма
/// не требует ничего сверх того, что уже есть в рантайме, поэтому новая зависимость (например,
/// MailKit) не заводилась: одна небольшая обязанность не стоит лишнего пакета в дереве зависимостей.
/// </summary>
internal sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task<bool> SendAsync(string toAddress, string subject, string bodyHtml, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            Timeout = settings.TimeoutSeconds * 1000,
        };

        if (!string.IsNullOrEmpty(settings.Username))
        {
            client.Credentials = new NetworkCredential(settings.Username, settings.Password);
        }

        using var message = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = subject,
            Body = bodyHtml,
            IsBodyHtml = true,
        };
        message.To.Add(toAddress);

        try
        {
            await client.SendMailAsync(message, cancellationToken);
            logger.LogInformation("Письмо отправлено: {ToAddress} — {Subject}", toAddress, subject);
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or SmtpFailedRecipientException or InvalidOperationException
            or System.Net.Sockets.SocketException or TimeoutException)
        {
            logger.LogWarning(ex, "Не удалось отправить письмо: {ToAddress} — {Subject}", toAddress, subject);
            return false;
        }
    }
}
